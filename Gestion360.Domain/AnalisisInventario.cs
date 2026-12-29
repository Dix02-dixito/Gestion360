namespace Gestion360.Domain;

public enum ClaseAbc { A, B, C }
public enum AccionInventario { Reponer, Liquidar }

public static class AnalisisInventario
{
    public static ClaseAbc Clasificar(decimal ventas, decimal acumuladoAnterior, decimal total)
    {
        if (ventas <= 0 || total <= 0) return ClaseAbc.C;
        if (acumuladoAnterior < total * 0.70m) return ClaseAbc.A;
        return acumuladoAnterior < total * 0.90m ? ClaseAbc.B : ClaseAbc.C;
    }

    public static AccionInventario? Recomendar(int stock, int minimo, long unidades30Dias, int ventas30Dias)
    {
        if (unidades30Dias > 0 && (stock <= minimo || stock * 30m <= unidades30Dias * 7m))
            return AccionInventario.Reponer;
        if (stock > minimo && ventas30Dias < 10 && stock > unidades30Dias)
            return AccionInventario.Liquidar;
        return null;
    }
}
