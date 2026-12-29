namespace Gestion360.Domain;

public enum Rol { Administrador }
public enum TipoNotificacion { StockBajo, Agotado, Entrega, Vencimiento, Cobranza, Pago, Presupuesto, Recordatorio }
public enum TipoArchivo { Logo, Avatar, Producto, Comprobante }

public sealed class Usuario : Entidad
{
    public required string Nombre { get; set; }
    public required string Correo { get; set; }
    public required string PasswordHash { get; set; }
    public Rol Rol { get; private set; } = Rol.Administrador;
    public string? Telefono { get; set; }
    public int IntentosFallidos { get; set; }
    public DateTime? BloqueadoHasta { get; set; }
    public Guid? AvatarId { get; set; }
}

public sealed class RefreshToken : RegistroUsuario
{
    public required string TokenHash { get; init; }
    public Guid FamiliaId { get; init; } = Guid.NewGuid();
    public DateTime ExpiraEn { get; init; }
    public DateTime? RevocadoEn { get; set; }
    public Guid? ReemplazadoPorId { get; set; }
}

public sealed class CodigoRecuperacion : RegistroUsuario
{
    public required string CodigoHash { get; init; }
    public DateTime ExpiraEn { get; init; }
    public DateTime? VerificadoEn { get; set; }
    public string? TokenRestablecimientoHash { get; set; }
    public DateTime? UsadoEn { get; set; }
    public int Intentos { get; set; }
}

public sealed class Negocio : RegistroUsuario
{
    public required string Nombre { get; set; }
    public string? Ruc { get; set; }
    public string? Rubro { get; set; }
    public string? Telefono { get; set; }
    public string? Direccion { get; set; }
    public string? Correo { get; set; }
    public string Moneda { get; private set; } = "PEN";
    public int StockMinimoPorDefecto { get; set; } = 5;
    public bool PreciosConIgv { get; set; } = true;
    public bool Alertas { get; set; } = true;
    public bool VentasAlCredito { get; set; }
    public Guid? LogoId { get; set; }
    public int PasoCompletado { get; set; }
}

public sealed class Preferencias : RegistroUsuario
{
    public Espacio? EspacioInicial { get; set; }
    public string Idioma { get; set; } = "es-PE";
    public string ZonaHoraria { get; set; } = "America/Lima";
    public bool Notificaciones { get; set; } = true;
    public bool Stock { get; set; } = true;
    public bool Pedidos { get; set; } = true;
    public bool Vencimientos { get; set; } = true;
    public bool Presupuestos { get; set; } = true;
    public bool Pagos { get; set; } = true;
}

public sealed class Notificacion : RegistroUsuario
{
    public string? ClaveAviso { get; init; }
    public TipoNotificacion Tipo { get; init; }
    public required string Titulo { get; init; }
    public required string Detalle { get; init; }
    public Espacio Espacio { get; init; }
    public required string Ruta { get; init; }
    public DateTime? LeidaEn { get; set; }
}

public sealed class Archivo : RegistroUsuario
{
    public TipoArchivo Tipo { get; init; }
    public required string NombreOriginal { get; init; }
    public required string ContentType { get; init; }
    public required string Clave { get; init; }
    public long Bytes { get; init; }
    public int? Ancho { get; init; }
    public int? Alto { get; init; }
}
