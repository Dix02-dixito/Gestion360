using Gestion360.Application.Configuracion;
using Gestion360.Domain;
using MediatR;
using static Gestion360.Application.Comercio.Reglas;

namespace Gestion360.Application.Comercio;

public sealed record DatosPedido(Guid ClienteId, CanalPedido Canal, DateTimeOffset FechaEntrega, List<ItemComercial> Items,
    decimal Anticipo = 0, string? Notas = null, Guid? CuentaId = null, MetodoPago? Metodo = null, byte[]? RowVersion = null);
public sealed record GuardarPedido(Guid? Id, DatosPedido Datos) : IRequest<PedidoDto>, ITransaccional;
public sealed record VerPedido(Guid Id) : IRequest<PedidoDto>;
public sealed record EstadoPedidoInput(EstadoPedido Estado, byte[]? RowVersion = null);
public sealed record CambiarPedido(Guid Id, EstadoPedidoInput Datos) : IRequest<PedidoDto>, ITransaccional;
public sealed record FiltrosPedidos : FiltrosFecha
{
    public CanalPedido? Canal { get; init; }
    public EstadoPedido? Estado { get; init; }
    public Guid? ClienteId { get; init; }
    public bool Archivados { get; init; }
}
public sealed record ListarPedidos(FiltrosPedidos Filtros) : IRequest<Pagina<PedidoResumenDto>>;
public sealed record Kanban(FiltrosPedidos Filtros) : IRequest<List<ColumnaPedidoDto>>;
public sealed record PedidoResumenDto(Guid Id, string Numero, Guid ClienteId, string Cliente, CanalPedido Canal,
    DateTime Fecha, DateTime FechaEntrega, EstadoPedido Estado, decimal Total, decimal Anticipo, decimal SaldoPendiente,
    string? Notas, byte[] RowVersion);
public sealed record ColumnaPedidoDto(EstadoPedido Estado, int Conteo, decimal Monto, Pagina<PedidoResumenDto> Pedidos);
public sealed record LineaPedidoDto(Guid ProductoId, string Producto, int Cantidad, decimal PrecioUnitario, decimal Total);
public sealed record HistorialPedidoDto(EstadoPedido Estado, DateTime Fecha, string? Observacion);
public sealed record PedidoDto(Guid Id, string Numero, Guid ClienteId, string Cliente, CanalPedido Canal, DateTime Fecha,
    DateTime FechaEntrega, EstadoPedido Estado, decimal Total, decimal Anticipo, decimal SaldoPendiente, string? Notas,
    List<LineaPedidoDto> Items, List<HistorialPedidoDto> Historial, List<CobroDto> Cobros, Guid? VentaId, byte[] RowVersion);

public sealed class Pedidos(IDatos db, TimeProvider reloj) : IRequestHandler<ListarPedidos, Pagina<PedidoResumenDto>>,
    IRequestHandler<VerPedido, PedidoDto>, IRequestHandler<GuardarPedido, PedidoDto>, IRequestHandler<Kanban, List<ColumnaPedidoDto>>,
    IRequestHandler<CambiarPedido, PedidoDto>
{
    private IQueryable<Pedido> Consulta(FiltrosPedidos f)
    {
        f.Validar("numero", "fecha", "fechaEntrega", "total", "estado");
        var rango = f.Fechas(reloj.GetUtcNow().UtcDateTime);
        var q = db.Leer<Pedido>(f.Archivados).Where(p => p.Fecha >= rango.Inicio && p.Fecha < rango.Fin);
        if (f.Archivados) q = q.Where(p => p.Estado == EstadoRegistro.Archivado);
        if (f.Canal.HasValue) q = q.Where(p => p.Canal == f.Canal);
        if (f.ClienteId.HasValue) q = q.Where(p => p.ClienteId == f.ClienteId);
        if (f.Estado.HasValue) q = q.Where(p => p.Situacion == f.Estado);
        if (f.Texto.Length > 0)
        {
            var clientes = db.Leer<Cliente>(true);
            q = q.Where(p => p.Numero.Contains(f.Texto) || clientes.Any(c => c.Id == p.ClienteId && c.Nombre.Contains(f.Texto)));
        }
        return q;
    }

    private IQueryable<PedidoResumenDto> Resumen(IQueryable<Pedido> q)
    {
        var clientes = db.Leer<Cliente>(true);
        return q.Select(p => new PedidoResumenDto(p.Id, p.Numero, p.ClienteId,
            clientes.Where(c => c.Id == p.ClienteId).Select(c => c.Nombre).First(), p.Canal, p.Fecha, p.FechaEntrega,
            p.Situacion, p.Total, p.Anticipo, p.SaldoPendiente, p.Notas, p.RowVersion));
    }

    private async Task<Pagina<PedidoResumenDto>> Paginar(IQueryable<Pedido> q, FiltrosPedidos f, CancellationToken ct)
    {
        var orden = f.SortBy switch
        {
            "numero" => f.Orden(q, p => p.Numero),
            "fecha" => f.Orden(q, p => p.Fecha, true),
            "total" => f.Orden(q, p => (double)p.Total),
            "estado" => f.Orden(q, p => p.Situacion),
            _ => f.Orden(q, p => p.FechaEntrega)
        };
        return f.Resultado(await db.Listar(Resumen(f.Corte(orden)), ct), await db.Contar(q, ct));
    }

    public Task<Pagina<PedidoResumenDto>> Handle(ListarPedidos r, CancellationToken ct) => Paginar(Consulta(r.Filtros), r.Filtros, ct);

    public async Task<List<ColumnaPedidoDto>> Handle(Kanban r, CancellationToken ct)
    {
        var q = Consulta(r.Filtros);
        var columnas = new List<ColumnaPedidoDto>();
        foreach (var estado in Enum.GetValues<EstadoPedido>())
        {
            var grupo = q.Where(p => p.Situacion == estado);
            var pagina = await Paginar(grupo, r.Filtros, ct);
            columnas.Add(new(estado, pagina.TotalItems, await db.Sumar(grupo.Select(p => p.Total), ct), pagina));
        }
        return columnas;
    }

    public async Task<PedidoDto> Handle(VerPedido r, CancellationToken ct)
    {
        var p = await db.Primero(Resumen(db.Leer<Pedido>().Where(p => p.Id == r.Id)), ct) ?? throw ErrorApi.NoExiste();
        var items = await db.Listar(from d in db.Leer<PedidoDetalle>()
                                    join producto in db.Leer<Producto>(true) on d.ProductoId equals producto.Id
                                    where d.PedidoId == r.Id
                                    orderby d.Id
                                    select new LineaPedidoDto(d.ProductoId, producto.Nombre, d.Cantidad, d.PrecioUnitario, d.Total), ct);
        var historial = await db.Listar(db.Leer<PedidoHistorialEstado>().Where(h => h.PedidoId == r.Id).OrderBy(h => h.Fecha)
            .Select(h => new HistorialPedidoDto(h.Situacion, h.Fecha, h.Observacion)), ct);
        var ventaId = await db.Primero(db.Leer<Venta>().Where(v => v.PedidoId == r.Id).Select(v => (Guid?)v.Id), ct);
        return new(p.Id, p.Numero, p.ClienteId, p.Cliente, p.Canal, p.Fecha, p.FechaEntrega, p.Estado, p.Total, p.Anticipo,
            p.SaldoPendiente, p.Notas, items, historial, await Cobros.Historial(db, null, r.Id, ct), ventaId, p.RowVersion);
    }

    public async Task<PedidoDto> Handle(GuardarPedido r, CancellationToken ct)
    {
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var d = r.Datos;
        Exigir(d.Notas?.Length is not > 240, "notas", "Las notas admiten hasta 240 caracteres.");
        Exigir(Intervalo.Local(d.FechaEntrega.UtcDateTime).Date >= Intervalo.Local(ahora).Date,
            "fechaEntrega", "La entrega no puede estar en una fecha pasada.");
        await db.Activo<Cliente>(d.ClienteId, "clienteId", ct);
        var negocio = await db.Exigir(db.Consultar<Negocio>(), ct);
        var p = r.Id.HasValue ? await db.Exigir(db.Consultar<Pedido>().Where(x => x.Id == r.Id), ct)
            : new Pedido
            {
                Numero = $"P-{ahora:yyyyMMdd}-{Guid.NewGuid():N}"[..22].ToUpperInvariant(),
                Fecha = ahora,
                PreciosConIgv = negocio.PreciosConIgv
            };
        var doc = await Operaciones.Preparar(db, d.Items, 0, p.PreciosConIgv ?? true, ct);
        Importe(d.Anticipo, "anticipo", true);
        Exigir(d.Anticipo <= doc.Importes.Total, "anticipo", "El anticipo supera el total.");
        var pagado = d.Anticipo;
        if (r.Id.HasValue)
        {
            p.VerificarVersion(d.RowVersion);
            if (p.Situacion != EstadoPedido.Pendiente) throw new ErrorApi(409, "Solo se editan pedidos pendientes.");
            pagado = p.Total - p.SaldoPendiente;
            Exigir(p.Anticipo == d.Anticipo, "anticipo", "Registra nuevos pagos mediante cobros.");
            Exigir(pagado == 0 || d.ClienteId == p.ClienteId, "clienteId", "Este pedido ya registra pagos.");
            Exigir(pagado <= doc.Importes.Total, "items", "El nuevo total es inferior al importe cobrado.");
            var anteriores = await db.Listar(db.Consultar<PedidoDetalle>().Where(x => x.PedidoId == p.Id), ct);
            foreach (var linea in anteriores) linea.Estado = EstadoRegistro.Archivado;
            db.MarcarCambio(p);
        }
        else
        {
            db.Agregar(p);
            db.Agregar(new PedidoHistorialEstado { PedidoId = p.Id, Situacion = EstadoPedido.Pendiente, Fecha = ahora });
            if (d.Anticipo > 0)
            {
                Exigir(d.Metodo.HasValue, "metodo", "Indica cómo se recibió el anticipo.");
                var cuenta = await db.CuentaComercial(d.CuentaId, ct);
                await Operaciones.Cobrar(db, cuenta, d.Anticipo, ahora, d.Metodo!.Value, ct, pedido: p, anticipo: true);
            }
        }
        p.ClienteId = d.ClienteId;
        p.Canal = d.Canal;
        p.FechaEntrega = d.FechaEntrega.UtcDateTime;
        p.Notas = d.Notas;
        p.Anticipo = d.Anticipo;
        p.Total = doc.Importes.Total;
        p.SaldoPendiente = p.Total - pagado;
        for (var i = 0; i < doc.Lineas.Count; i++)
        {
            var linea = doc.Lineas[i];
            db.Agregar(new PedidoDetalle
            {
                PedidoId = p.Id,
                ProductoId = linea.Producto.Id,
                Cantidad = linea.Cantidad,
                PrecioUnitario = linea.Precio,
                Total = doc.Importes.Lineas[i].Total
            });
        }
        await db.Guardar(ct);
        return await Handle(new VerPedido(p.Id), ct);
    }

    public async Task<PedidoDto> Handle(CambiarPedido r, CancellationToken ct)
    {
        var p = await db.Exigir(db.Consultar<Pedido>().Where(p => p.Id == r.Id), ct);
        p.VersionSiEnviada(r.Datos.RowVersion);
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var siguiente = r.Datos.Estado;
        Exigir(FlujoPedido.Permitido(p.Situacion, siguiente), "estado", $"No se permite pasar de {p.Situacion} a {siguiente}.");
        var pagado = p.Total - p.SaldoPendiente;
        if (siguiente == EstadoPedido.Cancelado)
        {
            if (pagado > 0) db.Agregar(new Devolucion
            {
                PedidoId = p.Id,
                Fecha = ahora,
                Monto = pagado,
                Motivo = "Cancelación del pedido",
                Solucion = SolucionDevolucion.Reembolso,
                Situacion = EstadoDevolucion.Pendiente
            });
            p.SaldoPendiente = 0;
        }
        if (siguiente == EstadoPedido.Entregado)
        {
            var negocio = await db.Exigir(db.Consultar<Negocio>(), ct);
            Exigir(p.SaldoPendiente == 0 || negocio.VentasAlCredito, "estado", "Cobra el saldo antes de entregar.");
            var cliente = await db.Exigir(db.ConArchivados<Cliente>().Where(c => c.Id == p.ClienteId), ct);
            var lineas = await db.Listar(db.Leer<PedidoDetalle>().Where(d => d.PedidoId == p.Id).OrderBy(d => d.Id), ct);
            var doc = await Operaciones.Preparar(db, lineas.Select(d => new ItemComercial(d.ProductoId, d.Cantidad)).ToList(),
                0, p.PreciosConIgv ?? true, ct, lineas.ToDictionary(l => l.ProductoId, l => l.PrecioUnitario));
            if (doc.Importes.Total != p.Total) throw new ErrorApi(409, "El total del pedido no coincide con sus líneas.");
            var pagos = await Cobros.Historial(db, null, p.Id, ct);
            Operaciones.Vender(db, doc, cliente, ahora, pagos.LastOrDefault()?.Metodo ?? MetodoPago.Efectivo,
                pagado, p.SaldoPendiente, ahora.AddDays(30), p.Id);
            p.SaldoPendiente = 0;
        }
        p.Situacion = siguiente;
        db.Agregar(new PedidoHistorialEstado { PedidoId = p.Id, Fecha = ahora, Situacion = siguiente });
        await db.Guardar(ct);
        return await Handle(new VerPedido(p.Id), ct);
    }
}
