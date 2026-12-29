namespace Gestion360.Domain;

public sealed record Costeo(decimal Materiales, decimal ManoObra, decimal CostosIndirectos, int Rendimiento)
{
    public decimal Total => Materiales + ManoObra + CostosIndirectos;
    public decimal Unitario => CalculoVenta.Redondear(Total / Rendimiento);
    public decimal GananciaLote(decimal precio) => precio * Rendimiento - Total;
    public decimal GananciaUnidad(decimal precio) => CalculoVenta.Redondear(GananciaLote(precio) / Rendimiento);
    public decimal Margen(decimal precio) => precio > 0
        ? CalculoVenta.Redondear(GananciaLote(precio) / (precio * Rendimiento) * 100) : 0;
    public decimal Participacion(decimal importe) => Total == 0 ? 0 : CalculoVenta.Redondear(importe / Total * 100);
}
