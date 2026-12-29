using Gestion360.Domain;

namespace Gestion360.Infrastructure.Seed;

internal sealed partial class EscenarioDemo
{
    private void ProgramarFinanzas()
    {
        var lima = TimeZoneInfo.FindSystemTimeZoneById("America/Lima");
        var hoy = TimeZoneInfo.ConvertTimeFromUtc(ahora, lima);
        var inicio = new DateTime(hoy.Year, hoy.Month, 1);
        var sueldo = Agregar(new CategoriaPersonal { Nombre = "Sueldo", Tipo = TipoCategoriaPersonal.Ingreso, Icono = "work" });
        (string Nombre, string Icono, decimal Gasto, decimal Presupuesto, TipoPersonal Tipo)[] conceptos =
        [
            ("Comida", "restaurant", 560, 640, TipoPersonal.Variable),
            ("Transporte", "bus", 165, 200, TipoPersonal.Variable),
            ("Vivienda", "home", 1100, 1200, TipoPersonal.Fijo),
            ("Entretenimiento", "sports_esports", 150, 180, TipoPersonal.Variable),
            ("Servicios", "bolt", 210, 250, TipoPersonal.Fijo),
            ("Suscripciones", "subscriptions", 69.90m, 80, TipoPersonal.Fijo),
            ("Compras personales", "shopping_cart", 235, 240, TipoPersonal.Variable)
        ];
        var categorias = conceptos.Select(c => Agregar(new CategoriaPersonal
        {
            Nombre = c.Nombre,
            Icono = c.Icono,
            Tipo = TipoCategoriaPersonal.Gasto
        })).ToArray();

        for (var mes = -5; mes <= 0; mes++)
        {
            var local = inicio.AddMonths(mes);
            var fecha = TimeZoneInfo.ConvertTimeToUtc(local, lima);
            var siguiente = TimeZoneInfo.ConvertTimeToUtc(local.AddMonths(1), lima);
            var ingreso = Agregar(new IngresoPersonal
            {
                Nombre = "Sueldo por soporte técnico",
                CuentaId = _cuentas[4].Id,
                CategoriaPersonalId = sueldo.Id,
                Frecuencia = Frecuencia.Mensual,
                DiaCobro = 1,
                Monto = 3600,
                Fecha = fecha,
                Tipo = TipoPersonal.Fijo,
                ProximaEjecucion = mes == 0 ? siguiente : null
            });
            _agenda.Add((fecha, () => RegistrarCaja(_cuentas[4], fecha, TipoMovimiento.Ingreso,
                ingreso.Monto, ingreso.Nombre, ingreso)));

            for (var i = 0; i < conceptos.Length; i++)
            {
                var concepto = conceptos[i];
                var dia = Math.Min(i * 3 + 2, mes == 0 ? hoy.Day : 28);
                var fechaPago = fecha.AddDays(dia - 1);
                var fijo = concepto.Tipo == TipoPersonal.Fijo;
                var gasto = Agregar(new GastoPersonal
                {
                    Descripcion = concepto.Nombre,
                    CategoriaPersonalId = categorias[i].Id,
                    CuentaId = _cuentas[4].Id,
                    Monto = concepto.Gasto + (fijo ? 0 : (mes + 5) * 4),
                    Fecha = fechaPago,
                    Tipo = concepto.Tipo,
                    DiaPago = fijo ? i * 3 + 2 : dia,
                    Frecuencia = fijo ? Frecuencia.Mensual : Frecuencia.Unica,
                    ProximaEjecucion = fijo && mes == 0 ? siguiente.AddDays(i * 3 + 1) : null
                });
                _agenda.Add((fechaPago, () => RegistrarCaja(_cuentas[4], fechaPago, TipoMovimiento.Egreso,
                    gasto.Monto, gasto.Descripcion, gasto)));
                Agregar(new Presupuesto
                {
                    Anio = local.Year,
                    Mes = local.Month,
                    Monto = concepto.Presupuesto,
                    CategoriaPersonalId = categorias[i].Id
                });
            }

            // Desglose estimado de consumos incluidos en los gastos anteriores, sin duplicar egresos.
            void Consumo(string descripcion, decimal costo, int veces, int categoria) =>
                Agregar(new GastoHormiga
                {
                    Descripcion = descripcion,
                    CostoUnitario = costo,
                    VecesAlMes = veces,
                    Mes = local.Month,
                    Anio = local.Year,
                    CategoriaPersonalId = categorias[categoria].Id
                });

            Consumo("Café para llevar", 8, 14 + mes, 0);
            Consumo("Snacks en tienda", 4.50m, 16, 0);
            Consumo("Taxi corto", 11, 5, 1);
            var recurrente = mes == 0;
            _agenda.Add((fecha, () => RegistrarCaja(_cuentas[0], fecha, TipoMovimiento.Egreso,
                1050m, "Alquiler Compuplaza", _rubros[2], recurrente: recurrente)));
            _agenda.Add((fecha, () => RegistrarCaja(_cuentas[0], fecha, TipoMovimiento.Egreso,
                95m, "Anuncios en Instagram", _rubros[4])));
        }

        var retiro = Agregar(new Transferencia
        {
            CuentaOrigenId = _cuentas[0].Id,
            CuentaDestinoId = _cuentas[3].Id,
            Fecha = ahora.AddDays(-7),
            Concepto = "Retiro para ahorro",
            Monto = 400,
            Tipo = TipoTransferencia.RetiroPropietario
        });
        _agenda.Add((retiro.Fecha, () =>
        {
            RegistrarCaja(_cuentas[0], retiro.Fecha, TipoMovimiento.Egreso, retiro.Monto, retiro.Concepto, retiro);
            RegistrarCaja(_cuentas[3], retiro.Fecha, TipoMovimiento.Ingreso, retiro.Monto, retiro.Concepto, retiro);
        }
        ));
        Agregar(new MetaAhorro
        {
            Nombre = "Fondo de emergencia",
            Monto = 6000,
            HorizonteMeses = 12,
            AhorroMensualObjetivo = 500,
            Fecha = ahora.AddMonths(-3)
        });
        Agregar(new Recordatorio { Titulo = "Pagar internet", Fecha = ahora.AddDays(3), Monto = 99, Frecuencia = Frecuencia.Mensual });
    }
}
