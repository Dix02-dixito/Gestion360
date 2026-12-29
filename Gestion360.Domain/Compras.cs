namespace Gestion360.Domain;

public enum CondicionCompra { Contado, Credito15, Credito30 }
public enum TipoLineaCompra { Producto, MateriaPrima }
public enum EstadoCompra { Registrada, Anulada }
public enum EstadoLote { EnProceso, Terminado }

public sealed class Proveedor : RegistroUsuario
{
    public required string RazonSocial { get; set; }
    public required string Ruc { get; set; }
    public string? Rubro { get; set; }
    public string? Contacto { get; set; }
    public string? Telefono { get; set; }
}

public sealed class Compra : RegistroUsuario
{
    public Guid ProveedorId { get; init; }
    public string? NombreProveedor { get; init; }
    public required string Comprobante { get; init; }
    public DateTime Fecha { get; init; }
    public CondicionCompra Condicion { get; init; }
    public Guid? CuentaId { get; init; }
    public Espacio Espacio { get; private set; } = Espacio.Negocio;
    public decimal Total { get; init; }
    public EstadoCompra Situacion { get; set; }
    public Guid? AdjuntoId { get; set; }
    public DateTime? AnuladaEn { get; set; }
}

public sealed class CompraDetalle : RegistroUsuario
{
    public Guid CompraId { get; init; }
    public string? NombreArticulo { get; init; }
    public TipoLineaCompra Tipo { get; init; }
    public Guid? ProductoId { get; init; }
    public Guid? MateriaPrimaId { get; init; }
    public decimal Cantidad { get; init; }
    public decimal CostoUnitario { get; init; }
    public decimal Total { get; init; }
}

public sealed class CuentaPorPagar : RegistroUsuario
{
    public Guid CompraId { get; init; }
    public DateTime Vencimiento { get; init; }
    public decimal Total { get; init; }
    public decimal SaldoPendiente { get; set; }
    public DateTime? PagadaEn { get; set; }

    public void AplicarPago(decimal monto, DateTime fecha)
    {
        if (Estado != EstadoRegistro.Activo || monto <= 0 || monto > SaldoPendiente || decimal.Round(monto, 2) != monto)
            throw new InvalidOperationException("El pago no es válido para esta deuda.");
        SaldoPendiente -= monto;
        if (SaldoPendiente == 0) PagadaEn = fecha;
    }
}

public sealed class PagoProveedor : RegistroUsuario
{
    public Guid CuentaPorPagarId { get; init; }
    public Guid CuentaId { get; init; }
    public Espacio Espacio { get; private set; } = Espacio.Negocio;
    public DateTime Fecha { get; init; }
    public decimal Monto { get; init; }
    public DateTime? AnuladoEn { get; set; }
}

public sealed class Receta : RegistroUsuario
{
    public required string Nombre { get; set; }
    public Guid ProductoId { get; set; }
    public int Rendimiento { get; set; }
    public decimal ManoObra { get; set; }
    public decimal CostosIndirectos { get; set; }
}

public sealed class RecetaInsumo : RegistroUsuario
{
    public Guid RecetaId { get; init; }
    public Guid MateriaPrimaId { get; init; }
    public decimal Cantidad { get; set; }
}

public sealed class LoteProduccion : RegistroUsuario
{
    public Guid RecetaId { get; init; }
    public Guid? ProductoId { get; init; }
    public string? NombreReceta { get; init; }
    public string? NombreProducto { get; init; }
    public decimal? CostoMateriales { get; init; }
    public decimal? ManoObra { get; init; }
    public decimal? CostosIndirectos { get; init; }
    public int NumeroLotes { get; init; }
    public int UnidadesPlanificadas { get; init; }
    public int UnidadesObtenidas { get; set; }
    public int Desperdicio { get; set; }
    public string? Motivo { get; set; }
    public required string Responsable { get; set; }
    public DateTime Fecha { get; init; }
    public decimal CostoTotal { get; init; }
    public EstadoLote Situacion { get; set; }
    public DateTime? TerminadoEn { get; set; }
}
