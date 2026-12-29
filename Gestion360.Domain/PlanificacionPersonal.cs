namespace Gestion360.Domain;

public enum AlertaPresupuesto { SinPresupuesto, Normal, Advertencia, Agotado, Excedido }

public sealed record AvancePresupuesto(decimal Disponible, decimal? Porcentaje, AlertaPresupuesto Alerta, decimal DisponiblePorDia)
{
    public static AvancePresupuesto Calcular(decimal? limite, decimal gastado, int diasRestantes)
    {
        if (limite < 0 || gastado < 0 || diasRestantes < 0)
            throw new ArgumentOutOfRangeException(nameof(limite), "Los valores no pueden ser negativos.");
        if (limite == null) return new(0, null, AlertaPresupuesto.SinPresupuesto, 0);
        var saldo = limite.Value - gastado;
        var alerta = saldo < 0 ? AlertaPresupuesto.Excedido : saldo == 0 ? AlertaPresupuesto.Agotado :
            gastado >= limite * 0.85m ? AlertaPresupuesto.Advertencia : AlertaPresupuesto.Normal;
        return new(saldo, limite == 0 ? null : CalculoVenta.Redondear(gastado * 100 / limite.Value), alerta,
            diasRestantes == 0 ? 0 : decimal.Floor(Math.Max(0, saldo) * 100 / diasRestantes) / 100);
    }
}

public static class PlanAhorro
{
    public static decimal Reducir(decimal costo, int veces, decimal porcentaje)
    {
        if (costo <= 0 || veces <= 0 || porcentaje is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(porcentaje));
        return CalculoVenta.Redondear(costo * veces * porcentaje / 100);
    }

    public static decimal? Meses(decimal meta, decimal ahorroMensual)
    {
        if (meta <= 0) throw new ArgumentOutOfRangeException(nameof(meta));
        return ahorroMensual <= 0 ? null : decimal.Ceiling(meta / ahorroMensual);
    }
}

public static class AgendaPersonal
{
    // Se trabaja en hora local para que el vencimiento del 31 vuelva al 31 tras un mes corto.
    public static IEnumerable<DateTime> FechasDelMes(DateTime mes, int dia, Frecuencia frecuencia, TimeSpan hora)
    {
        if (dia is < 1 or > 31) throw new ArgumentOutOfRangeException(nameof(dia));
        var fin = DateTime.DaysInMonth(mes.Year, mes.Month);
        DateTime Fecha(int d) => new DateTime(mes.Year, mes.Month, Math.Min(fin, d)).Add(hora);
        if (frecuencia == Frecuencia.Quincenal)
        {
            yield return Fecha(dia > 15 ? dia - 15 : dia);
            yield return Fecha(dia > 15 ? dia : dia + 15);
        }
        else if (frecuencia == Frecuencia.Mensual) yield return Fecha(dia);
    }

    public static DateTime? Siguiente(DateTime actual, int dia, Frecuencia frecuencia)
    {
        if (frecuencia is not (Frecuencia.Mensual or Frecuencia.Quincenal)) return null;
        return FechasDelMes(actual, dia, frecuencia, actual.TimeOfDay)
            .Concat(FechasDelMes(actual.AddMonths(1), dia, frecuencia, actual.TimeOfDay))
            .First(d => d > actual);
    }
}
