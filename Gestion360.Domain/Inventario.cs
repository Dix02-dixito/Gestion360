namespace Gestion360.Domain;

public enum TipoMovimientoInventario
{
    EntradaCompra, SalidaVenta, EntradaProduccion, ConsumoProduccion, AjustePositivo,
    AjusteNegativo, DevolucionCliente, AnulacionVenta, AnulacionCompra, SalidaCambio
}
public enum MotivoAjuste { ConteoFisico, MermaODano, Vencido, Muestra, RoboPerdida, ErrorRegistro }
public enum UnidadMedida { kg, g, l, m, und }

public sealed class Categoria : RegistroUsuario
{
    public required string Nombre { get; set; }
    public string? Descripcion { get; set; }
    public string? Color { get; set; }
}

public sealed class Producto : RegistroUsuario
{
    public required string Sku { get; set; }
    public required string Nombre { get; set; }
    public Guid CategoriaId { get; set; }
    public Guid? ProveedorId { get; set; }
    public string? Ubicacion { get; set; }
    public string? Descripcion { get; set; }
    public decimal Costo { get; set; }
    public decimal Precio { get; set; }
    private int _stockInicial;
    public int StockInicial
    {
        get => _stockInicial;
        init => Stock = _stockInicial = value;
    }
    public int Stock { get; private set; }
    public int StockMinimo { get; set; }

    public void AplicarStock(int variacion)
    {
        var nuevo = checked(Stock + variacion);
        if (nuevo < 0) throw new InvalidOperationException("El producto no tiene stock suficiente.");
        Stock = nuevo;
    }
}

public sealed class ProductoImagen : RegistroUsuario
{
    public Guid ProductoId { get; init; }
    public Guid OriginalId { get; init; }
    public Guid MedianaId { get; init; }
    public Guid MiniaturaId { get; init; }
    public bool Principal { get; set; }
}

public sealed class MateriaPrima : RegistroUsuario
{
    public required string Nombre { get; set; }
    public UnidadMedida Unidad { get; set; }
    public decimal Costo { get; set; }
    private decimal _stockInicial;
    public decimal StockInicial
    {
        get => _stockInicial;
        init => Stock = _stockInicial = value;
    }
    public decimal Stock { get; private set; }
    public decimal StockMinimo { get; set; }
    public Guid? ProveedorId { get; set; }

    public void AplicarStock(decimal variacion)
    {
        if (Stock + variacion < 0) throw new InvalidOperationException("Insumos insuficientes.");
        Stock += variacion;
    }
}

public sealed class MovimientoInventario : RegistroUsuario
{
    public Guid? ProductoId { get; init; }
    public Guid? MateriaPrimaId { get; init; }
    public TipoMovimientoInventario Tipo { get; init; }
    public DateTime Fecha { get; init; }
    public decimal Cantidad { get; init; }
    public decimal StockResultante { get; init; }
    public decimal CostoUnitario { get; init; }
    public Guid? CompraId { get; init; }
    public Guid? VentaId { get; init; }
    public Guid? LoteId { get; init; }
    public Guid? AjusteId { get; init; }
    public Guid? DevolucionId { get; init; }
}

public sealed class AjusteInventario : RegistroUsuario
{
    public Guid? MateriaPrimaId { get; init; }
    public Guid? ProductoId { get; init; }
    public bool Aumentar { get; init; }
    public decimal Cantidad { get; init; }
    public MotivoAjuste Motivo { get; init; }
    public string? Observacion { get; init; }
    public DateTime Fecha { get; init; }
}
