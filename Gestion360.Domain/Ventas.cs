namespace Gestion360.Domain;

public enum TipoCliente { Persona, Empresa }
public enum MetodoPago { Efectivo, Yape, Plin, Tarjeta, Transferencia }
public enum EstadoVenta { Pagada, Parcial, Anulada }
public enum CanalPedido { WhatsApp, Tienda, Instagram, Telefono }
public enum EstadoPedido { Pendiente, EnPreparacion, Listo, Entregado, Cancelado }
public enum SolucionDevolucion { Reembolso, Cambio, NotaCredito }
public enum EstadoDevolucion { Pendiente, EnRevision, Aprobada, Rechazada }

public sealed class Cliente : RegistroUsuario
{
    public required string Nombre { get; set; }
    public TipoCliente Tipo { get; set; }
    public string? Telefono { get; set; }
    public string? Correo { get; set; }
    public string? Distrito { get; set; }
}

public sealed class Venta : RegistroUsuario
{
    public required string Numero { get; init; }
    public Guid? ClienteId { get; init; }
    public string? NombreCliente { get; init; }
    public bool? PreciosConIgv { get; init; }
    public Guid? PedidoId { get; init; }
    public DateTime Fecha { get; init; }
    public DateTime? Vencimiento { get; init; }
    public decimal Subtotal { get; init; }
    public decimal Descuento { get; init; }
    public decimal BaseImponible { get; init; }
    public decimal Igv { get; init; }
    public decimal Total { get; init; }
    public decimal SaldoPendiente { get; set; }
    public MetodoPago Metodo { get; init; }
    public decimal MontoRecibido { get; init; }
    public decimal Vuelto { get; init; }
    public EstadoVenta Situacion { get; set; }
    public DateTime? AnuladaEn { get; set; }
}

public sealed class VentaDetalle : RegistroUsuario
{
    public Guid VentaId { get; init; }
    public Guid ProductoId { get; init; }
    public int Cantidad { get; init; }
    public decimal PrecioUnitario { get; init; }
    public string? NombreProducto { get; init; }
    public decimal CostoUnitario { get; init; }
    public decimal Descuento { get; init; }
    public decimal Total { get; init; }
}

public sealed class Pedido : RegistroUsuario
{
    public required string Numero { get; init; }
    public Guid ClienteId { get; set; }
    public CanalPedido Canal { get; set; }
    public DateTime Fecha { get; init; }
    public DateTime FechaEntrega { get; set; }
    public decimal Total { get; set; }
    public decimal Anticipo { get; set; }
    public bool? PreciosConIgv { get; init; }
    public decimal SaldoPendiente { get; set; }
    public string? Notas { get; set; }
    public EstadoPedido Situacion { get; set; }
}

public sealed class PedidoDetalle : RegistroUsuario
{
    public Guid PedidoId { get; init; }
    public Guid ProductoId { get; init; }
    public int Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
    public decimal Total { get; set; }
}

public sealed class PedidoHistorialEstado : RegistroUsuario
{
    public Guid PedidoId { get; init; }
    public EstadoPedido Situacion { get; init; }
    public DateTime Fecha { get; init; }
    public string? Observacion { get; init; }
}

public sealed class Cobro : RegistroUsuario
{
    public Guid? VentaId { get; init; }
    public Guid? PedidoId { get; init; }
    public Guid CuentaId { get; init; }
    public Espacio Espacio { get; private set; } = Espacio.Negocio;
    public decimal Monto { get; init; }
    public MetodoPago Metodo { get; init; }
    public DateTime Fecha { get; init; }
    public bool EsAnticipo { get; init; }
    public DateTime? AnuladoEn { get; set; }
}

public sealed class Devolucion : RegistroUsuario
{
    public Guid? VentaId { get; init; }
    public Guid? ProductoId { get; init; }
    public Guid? PedidoId { get; init; }
    public int Cantidad { get; set; }
    public decimal Monto { get; set; }
    public required string Motivo { get; set; }
    public decimal CreditoAplicado { get; set; }
    public SolucionDevolucion Solucion { get; set; }
    public bool ReingresarStock { get; set; }
    public EstadoDevolucion Situacion { get; set; }
    public DateTime Fecha { get; init; }
    public DateTime? ResueltaEn { get; set; }
}
