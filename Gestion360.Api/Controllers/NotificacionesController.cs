using Gestion360.Application.Configuracion;
using Gestion360.Domain;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Gestion360.Api.Controllers;

/// <summary>Centro de avisos privados de ambos espacios.</summary>
[Route("api/v1/notificaciones")]
public sealed class NotificacionesController(ISender bus) : PrivadoController(bus)
{
    /// <summary>Lista avisos por espacio, lectura, búsqueda y orden.</summary>
    [HttpGet, ProducesResponseType<Pagina<NotificacionDto>>(200)]
    public Task<Pagina<NotificacionDto>> Listar([FromQuery] ListarNotificaciones filtros, CancellationToken ct) =>
        Bus.Send(filtros, ct);

    /// <summary>Marca una notificación como leída.</summary>
    [HttpPatch("{id:guid}/leer"), ProducesResponseType(204)]
    public Task<IActionResult> Leer(Guid id, CancellationToken ct) => Ejecutar(new LeerNotificacion(id), ct);

    /// <summary>Marca todas como leídas, opcionalmente en un solo espacio.</summary>
    [HttpPatch("leer-todas"), ProducesResponseType(204)]
    public Task<IActionResult> LeerTodas([FromQuery] Espacio? espacio, CancellationToken ct) =>
        Ejecutar(new LeerTodas(espacio), ct);

    /// <summary>Archiva una notificación sin borrar su historial.</summary>
    [HttpDelete("{id:guid}"), ProducesResponseType(204)]
    public Task<IActionResult> Eliminar(Guid id, CancellationToken ct) => Ejecutar(new EliminarNotificacion(id), ct);

    /// <summary>Consulta qué tipos de alerta están habilitados.</summary>
    [HttpGet("preferencias"), ProducesResponseType<AvisosDto>(200)]
    public Task<AvisosDto> Preferencias(CancellationToken ct) => Bus.Send(new VerAvisos(), ct);

    /// <summary>Guarda la selección de alertas y devuelve la nueva versión.</summary>
    [HttpPut("preferencias"), ProducesResponseType<AvisosDto>(200)]
    public Task<AvisosDto> GuardarPreferencias(EditarAvisos solicitud, CancellationToken ct) => Bus.Send(solicitud, ct);
}
