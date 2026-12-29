namespace Gestion360.Domain;

public enum TipoPersonal { Fijo, Variable }
public enum TipoCategoriaPersonal { Gasto, Ingreso }
public enum Frecuencia { Mensual, Quincenal, PorProyecto, Unica }

public sealed class IngresoPersonal : RegistroUsuario
{
    public required string Nombre { get; set; }
    public TipoPersonal Tipo { get; set; }
    public decimal Monto { get; set; }
    public Frecuencia Frecuencia { get; set; }
    public int? DiaCobro { get; set; }
    public DateTime Fecha { get; set; }
    public Guid CuentaId { get; set; }
    public Espacio Espacio { get; private set; } = Espacio.Personal;
    public Guid? CategoriaPersonalId { get; set; }
    public Guid? OrigenId { get; init; }
    public DateTime? ProximaEjecucion { get; set; }
}

public sealed class GastoPersonal : RegistroUsuario
{
    public required string Descripcion { get; set; }
    public Guid CategoriaPersonalId { get; set; }
    public TipoPersonal Tipo { get; set; }
    public decimal Monto { get; set; }
    public Frecuencia Frecuencia { get; set; }
    public int? DiaPago { get; set; }
    public DateTime Fecha { get; set; }
    public Guid CuentaId { get; set; }
    public Espacio Espacio { get; private set; } = Espacio.Personal;
    public Guid? OrigenId { get; init; }
    public DateTime? ProximaEjecucion { get; set; }
}

public sealed class CategoriaPersonal : RegistroUsuario
{
    public required string Nombre { get; set; }
    public TipoCategoriaPersonal Tipo { get; set; }
    public string? Icono { get; set; }
}

public sealed class Presupuesto : RegistroUsuario
{
    public Guid CategoriaPersonalId { get; init; }
    public int Anio { get; init; }
    public int Mes { get; init; }
    public decimal Monto { get; set; }
}

public sealed class GastoHormiga : RegistroUsuario
{
    public required string Descripcion { get; set; }
    public decimal CostoUnitario { get; set; }
    public int VecesAlMes { get; set; }
    public int Anio { get; set; }
    public int Mes { get; set; }
    public Guid? CategoriaPersonalId { get; set; }
}

public sealed class Recordatorio : RegistroUsuario
{
    public required string Titulo { get; set; }
    public string? Detalle { get; set; }
    public DateTime Fecha { get; set; }
    public decimal? Monto { get; set; }
    public Frecuencia Frecuencia { get; set; } = Frecuencia.Unica;
    public bool Completado { get; set; }
}

public sealed class MetaAhorro : RegistroUsuario
{
    public required string Nombre { get; set; }
    public decimal Monto { get; set; }
    public int HorizonteMeses { get; set; }
    public DateTime Fecha { get; init; }
    public decimal AhorroMensualObjetivo { get; set; }
}
