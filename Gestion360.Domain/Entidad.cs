namespace Gestion360.Domain;

public enum EstadoRegistro { Activo, Inactivo, Archivado }
public enum Espacio { Negocio, Personal }

public abstract class Entidad
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public EstadoRegistro Estado { get; set; } = EstadoRegistro.Activo;
    public DateTime CreatedAt { get; internal set; }
    public Guid CreatedBy { get; internal set; }
    public DateTime UpdatedAt { get; internal set; }
    public Guid UpdatedBy { get; internal set; }
    public byte[] RowVersion { get; internal set; } = [];
}

public abstract class RegistroUsuario : Entidad
{
    public Guid UserId { get; internal set; }
}
