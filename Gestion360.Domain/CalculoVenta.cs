namespace Gestion360.Domain;

public sealed record ImporteLinea(decimal Descuento, decimal Total);

public sealed record CalculoVenta(decimal Subtotal, decimal Descuento, decimal BaseImponible, decimal Igv,
    decimal Total, IReadOnlyList<ImporteLinea> Lineas)
{
    public static decimal Redondear(decimal valor) => decimal.Round(valor, 2, MidpointRounding.AwayFromZero);

    public static CalculoVenta Calcular(IReadOnlyList<decimal> importes, decimal descuento, bool preciosConIgv)
    {
        if (importes.Count == 0 || importes.Any(x => x <= 0 || Redondear(x) != x))
            throw new ArgumentException("Los importes de línea deben ser positivos con dos decimales.", nameof(importes));
        var subtotal = importes.Sum();
        if (descuento < 0 || descuento > subtotal || Redondear(descuento) != descuento)
            throw new ArgumentOutOfRangeException(nameof(descuento));
        var neto = subtotal - descuento;
        var total = preciosConIgv ? neto : Redondear(neto * 1.18m);
        var baseImponible = preciosConIgv ? Redondear(total / 1.18m) : neto;

        // Redondear los acumulados evita perder céntimos al repartir un descuento entre líneas.
        var lineas = new List<ImporteLinea>();
        decimal acumulado = 0, rebaja = 0, bruto = 0;
        foreach (var importe in importes)
        {
            acumulado += importe;
            var nuevaRebaja = Redondear(acumulado / subtotal * descuento);
            var nuevoBruto = Redondear((acumulado - nuevaRebaja) * (preciosConIgv ? 1m : 1.18m));
            lineas.Add(new(nuevaRebaja - rebaja, nuevoBruto - bruto));
            (rebaja, bruto) = (nuevaRebaja, nuevoBruto);
        }
        return new(subtotal, descuento, baseImponible, total - baseImponible, total, lineas);
    }
}

public static class FlujoPedido
{
    public static bool Permitido(EstadoPedido actual, EstadoPedido siguiente) => (actual, siguiente) switch
    {
        (EstadoPedido.Pendiente, EstadoPedido.EnPreparacion) or
        (EstadoPedido.EnPreparacion, EstadoPedido.Listo) or
        (EstadoPedido.Listo, EstadoPedido.Entregado) => true,
        (EstadoPedido.Pendiente or EstadoPedido.EnPreparacion or EstadoPedido.Listo, EstadoPedido.Cancelado) => true,
        _ => false
    };
}
