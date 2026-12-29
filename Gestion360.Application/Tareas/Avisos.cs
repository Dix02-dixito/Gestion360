using Gestion360.Application.Comercio;
using Gestion360.Application.Personal;
using Gestion360.Domain;
using MediatR;

namespace Gestion360.Application.Tareas;

public enum Proceso { Stock, Agenda, Recurrencias }
public sealed record GenerarAvisos(Proceso Proceso) : IRequest<int>, ITransaccional;

public sealed class Avisos(IDatos db, TimeProvider reloj) : IRequestHandler<GenerarAvisos, int>
{
    public async Task<int> Handle(GenerarAvisos r, CancellationToken ct)
    {
        var pref = await db.Primero(db.Leer<Preferencias>(), ct) ?? new Preferencias();
        if (!pref.Notificaciones) return 0;
        var negocio = (await db.Primero(db.Leer<Negocio>(), ct))?.Alertas ?? true;
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var dia = Intervalo.Local(ahora).Date;
        var inicio = Intervalo.Utc(dia);
        var fin = Intervalo.Utc(dia.AddDays(1));
        var claves = (await db.Listar(db.Leer<Notificacion>(true).Where(n => n.CreatedAt >= inicio && n.CreatedAt < fin &&
            n.ClaveAviso != null).Select(n => n.ClaveAviso!), ct)).ToHashSet();
        var nuevas = 0;
        void Avisar(TipoNotificacion tipo, string clave, string titulo, string detalle, string ruta, Espacio espacio = Espacio.Negocio)
        {
            var referencia = $"{dia:yyyyMMdd}/{tipo}/{clave}";
            if (!claves.Add(referencia)) return;
            db.Agregar(new Notificacion
            {
                Tipo = tipo,
                ClaveAviso = referencia,
                Espacio = espacio,
                Titulo = titulo,
                Detalle = detalle,
                Ruta = ruta
            });
            nuevas++;
        }

        if (r.Proceso == Proceso.Stock && negocio && pref.Stock)
        {
            void Revisar(string recurso, Guid id, string nombre, decimal cantidad, decimal minimo)
            {
                var agotado = cantidad == 0;
                Avisar(agotado ? TipoNotificacion.Agotado : TipoNotificacion.StockBajo, $"{recurso}/{id}",
                    agotado ? "Existencias agotadas" : "Stock bajo",
                    $"{nombre} tiene {cantidad:0.##} en stock. Mínimo configurado de {minimo:0.##}.", $"/negocio/{recurso}/{id}");
            }
            foreach (var x in await db.Listar(db.Leer<Producto>().Where(x => x.Estado == EstadoRegistro.Activo && x.Stock <= x.StockMinimo), ct))
                Revisar("productos", x.Id, x.Nombre, x.Stock, x.StockMinimo);
            foreach (var x in await db.Listar(db.Leer<MateriaPrima>().Where(x => x.Estado == EstadoRegistro.Activo && x.Stock <= x.StockMinimo), ct))
                Revisar("materias-primas", x.Id, x.Nombre, x.Stock, x.StockMinimo);
        }
        if (r.Proceso == Proceso.Agenda)
        {
            var pendientes = db.Leer<Pedido>().Where(p => p.Estado == EstadoRegistro.Activo &&
                p.Situacion != EstadoPedido.Entregado && p.Situacion != EstadoPedido.Cancelado);
            if (negocio && pref.Pedidos)
                foreach (var p in await db.Listar(pendientes.Where(x => x.FechaEntrega >= inicio && x.FechaEntrega < fin), ct))
                    Avisar(TipoNotificacion.Entrega, p.Id.ToString(), "Entrega de hoy",
                        $"El pedido {p.Numero} se entrega hoy.", $"/negocio/pedidos/{p.Id}");
            if (negocio && pref.Vencimientos)
            {
                var desde = Intervalo.Utc(dia.AddDays(3));
                var hasta = Intervalo.Utc(dia.AddDays(4));
                var facturas = from deuda in db.Leer<CuentaPorPagar>()
                               join compra in db.Leer<Compra>() on deuda.CompraId equals compra.Id
                               where deuda.SaldoPendiente > 0 && compra.Situacion == EstadoCompra.Registrada &&
                                   deuda.Vencimiento >= desde && deuda.Vencimiento < hasta
                               select new { deuda.Id, deuda.SaldoPendiente, compra.Comprobante };
                foreach (var f in await db.Listar(facturas, ct))
                    Avisar(TipoNotificacion.Vencimiento, f.Id.ToString(), "Factura por vencer",
                        $"El comprobante {f.Comprobante} vence en tres días. Saldo S/ {f.SaldoPendiente:F2}.", "/negocio/cuentas-por-pagar");
                var vencidas = db.Leer<Venta>().Where(v => v.Situacion == EstadoVenta.Parcial && v.SaldoPendiente > 0 &&
                    v.Vencimiento < ahora && v.ClienteId != null).Select(v => new { Cliente = v.ClienteId!.Value, v.SaldoPendiente });
                var atrasados = pendientes.Where(p => p.SaldoPendiente > 0 && p.FechaEntrega < ahora)
                    .Select(p => new { Cliente = p.ClienteId, p.SaldoPendiente });
                var saldos = (await db.Listar(vencidas, ct)).Concat(await db.Listar(atrasados, ct))
                    .GroupBy(x => x.Cliente).ToDictionary(g => g.Key, g => g.Sum(x => x.SaldoPendiente));
                var ids = saldos.Keys.ToArray();
                if (ids.Length > 0)
                    foreach (var c in await db.Listar(db.Leer<Cliente>(true).Where(c => ids.Contains(c.Id)), ct))
                        Avisar(TipoNotificacion.Cobranza, c.Id.ToString(), "Saldo vencido",
                            $"{c.Nombre} tiene S/ {saldos[c.Id]:F2} pendientes.", $"/negocio/cuentas-por-cobrar?clienteId={c.Id}");
            }
            if (pref.Pagos)
            {
                var rango = new Intervalo(inicio, Intervalo.Utc(dia.AddDays(4)));
                foreach (var e in await Calendario.Eventos(db, rango, true, ct))
                {
                    var fecha = Intervalo.Local(e.Fecha);
                    Avisar(e.Tipo == TipoEventoPersonal.Recordatorio ? TipoNotificacion.Recordatorio : TipoNotificacion.Pago,
                        $"{e.Id}/{fecha:yyyyMMdd}", "Próximo en tu calendario", $"{e.Titulo} el {fecha:dd/MM/yyyy}.",
                        $"/personal/calendario?anio={fecha.Year}&mes={fecha.Month}", Espacio.Personal);
                }
            }
            if (pref.Presupuestos)
                foreach (var p in await Presupuestos.Calcular(db, MesPersonal.De(dia), ahora, ct))
                {
                    if (p.Alerta is AlertaPresupuesto.Normal or AlertaPresupuesto.SinPresupuesto) continue;
                    Avisar(TipoNotificacion.Presupuesto, $"{p.CategoriaId}/{p.Alerta}", $"Presupuesto de {p.Categoria}",
                        $"{p.Alerta}. Gastaste S/ {p.Gastado:F2} de S/ {p.Presupuesto:F2}.", "/personal/presupuestos", Espacio.Personal);
                }
        }
        if (nuevas > 0) await db.Guardar(ct);
        return nuevas;
    }
}
