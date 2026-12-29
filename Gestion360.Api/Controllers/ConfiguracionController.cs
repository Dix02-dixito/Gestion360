using Gestion360.Application.Comercio;
using Gestion360.Application.Acceso;
using Gestion360.Application.Archivos;
using Gestion360.Application.Configuracion;
using Gestion360.Domain;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Gestion360.Api.Controllers;

/// <summary>Convenciones comunes de las rutas privadas del administrador.</summary>
[ApiController, Authorize(Roles = "Administrador")]
[ProducesResponseType<ValidationProblemDetails>(400)]
[ProducesResponseType<ProblemDetails>(401)]
[ProducesResponseType<ProblemDetails>(403)]
[ProducesResponseType<ProblemDetails>(404)]
[ProducesResponseType<ProblemDetails>(409)]
public abstract class PrivadoController(ISender bus) : ControllerBase
{
    /// <summary>Envía comandos y consultas de la solicitud actual.</summary>
    protected ISender Bus { get; } = bus;
    /// <summary>Ejecuta un comando sin cuerpo de respuesta.</summary>
    protected async Task<IActionResult> Ejecutar(IRequest solicitud, CancellationToken ct)
    {
        await Bus.Send(solicitud, ct);
        return NoContent();
    }

    /// <summary>Mantiene abierto el archivo durante el procesamiento.</summary>
    protected async Task<ImagenDto> Subir(IFormFile archivo, TipoArchivo tipo, Guid? productoId, CancellationToken ct)
    {
        await using var stream = archivo.OpenReadStream();
        return await Bus.Send(new SubirImagen(stream, archivo.FileName, archivo.Length, tipo, productoId), ct);
    }
}

/// <summary>Datos y preferencias del administrador autenticado.</summary>
[Route("api/v1/perfil")]
public sealed class PerfilController(ISender bus) : PrivadoController(bus)
{
    /// <summary>Obtiene el perfil y la versión actual de sus preferencias.</summary>
    [HttpGet, ProducesResponseType<PerfilDto>(200)]
    public Task<PerfilDto> Obtener(CancellationToken ct) => Bus.Send(new VerPerfil(), ct);

    /// <summary>Actualiza el perfil. Cambiar de correo requiere la contraseña actual.</summary>
    [HttpPut, ProducesResponseType<PerfilDto>(200)]
    public Task<PerfilDto> Actualizar(EditarPerfil solicitud, CancellationToken ct) => Bus.Send(solicitud, ct);

    /// <summary>Actualiza idioma, zona horaria, espacio al iniciar y notificaciones.</summary>
    [HttpPut("preferencias"), ProducesResponseType<PreferenciasDto>(200)]
    public Task<PreferenciasDto> Preferencias(EditarPreferencias solicitud, CancellationToken ct) => Bus.Send(solicitud, ct);

    /// <summary>Cambia la contraseña y cierra las sesiones abiertas.</summary>
    [HttpPut("password"), EnableRateLimiting("acceso"), ProducesResponseType(204), ProducesResponseType<ProblemDetails>(429)]
    public Task<IActionResult> Password(CambiarPassword solicitud, CancellationToken ct) => Ejecutar(solicitud, ct);

    /// <summary>Recorta el avatar en formato cuadrado y lo convierte a WebP.</summary>
    [HttpPost("avatar"), Consumes("multipart/form-data"), RequestSizeLimit(Imagenes.MaximoBytes + 65536)]
    [ProducesResponseType<ImagenDto>(200), ProducesResponseType<ProblemDetails>(413)]
    public Task<ImagenDto> Avatar(IFormFile archivo, CancellationToken ct) => Subir(archivo, TipoArchivo.Avatar, null, ct);
}

/// <summary>Asistente y configuración del negocio.</summary>
[Route("api/v1/negocio")]
public sealed class NegocioController(ISender bus) : PrivadoController(bus)
{
    /// <summary>Obtiene indicadores, variaciones y series del negocio por periodo o fechas en Lima.</summary>
    [HttpGet("dashboard"), ProducesResponseType<DashboardDto>(200)]
    public Task<DashboardDto> Dashboard([FromQuery] DashboardNegocio filtros, CancellationToken ct) => Bus.Send(filtros, ct);

    /// <summary>Consulta la configuración vigente del negocio.</summary>
    [HttpGet, ProducesResponseType<NegocioDto>(200)]
    public Task<NegocioDto> Obtener(CancellationToken ct) => Bus.Send(new VerNegocio(), ct);

    /// <summary>Guarda datos del negocio o completa un paso del asistente.</summary>
    [HttpPut, ProducesResponseType<NegocioDto>(200)]
    public Task<NegocioDto> Guardar(GuardarNegocio solicitud, CancellationToken ct) => Bus.Send(solicitud, ct);

    /// <summary>Indica el último paso completado y el siguiente de los tres pasos.</summary>
    [HttpGet("setup-status"), ProducesResponseType<SetupDto>(200)]
    public Task<SetupDto> Avance(CancellationToken ct) => Bus.Send(new VerAvance(), ct);

    /// <summary>Optimiza y sustituye el logo manteniendo sus proporciones.</summary>
    [HttpPost("logo"), Consumes("multipart/form-data"), RequestSizeLimit(Imagenes.MaximoBytes + 65536)]
    [ProducesResponseType<ImagenDto>(200), ProducesResponseType<ProblemDetails>(413)]
    public Task<ImagenDto> Logo(IFormFile archivo, CancellationToken ct) => Subir(archivo, TipoArchivo.Logo, null, ct);
}

/// <summary>Selección de espacio.</summary>
[Route("api/v1/espacios")]
public sealed class EspaciosController(ISender bus) : PrivadoController(bus)
{
    /// <summary>Devuelve saldos e indicadores del mes actual en Lima para cada espacio.</summary>
    [HttpGet("resumen"), ProducesResponseType<EspaciosDto>(200)]
    public Task<EspaciosDto> Resumen(CancellationToken ct) => Bus.Send(new ResumenEspacios(), ct);
}
