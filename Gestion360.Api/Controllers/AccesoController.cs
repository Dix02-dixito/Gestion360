using Gestion360.Api.Configuracion;
using Gestion360.Application.Acceso;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Gestion360.Api.Controllers;

/// <summary>Acceso y recuperación de credenciales.</summary>
[ApiController, AllowAnonymous, Route("api/v1/auth")]
[ProducesResponseType<ValidationProblemDetails>(400)]
[ProducesResponseType<ProblemDetails>(429)]
public sealed class AuthController(ISender bus) : ControllerBase
{
    /// <summary>Inicia sesión y entrega un JWT de 15 minutos y un refresh token de 7 días.</summary>
    [HttpPost("login"), EnableRateLimiting("red-compartida"), ServiceFilter<LimitePorCorreo>]
    [ProducesResponseType<SesionDto>(200), ProducesResponseType<ProblemDetails>(401), ProducesResponseType<ProblemDetails>(423)]
    public Task<SesionDto> Login(Login solicitud, CancellationToken ct) => bus.Send(solicitud, ct);

    /// <summary>Rota el refresh token. Reutilizar el anterior revoca la sesión.</summary>
    [HttpPost("refresh")]
    [ProducesResponseType<SesionDto>(200), ProducesResponseType<ProblemDetails>(401)]
    public Task<SesionDto> Renovar(Renovar solicitud, CancellationToken ct) => bus.Send(solicitud, ct);

    /// <summary>Revoca la sesión asociada al refresh token enviado.</summary>
    [HttpPost("logout")]
    [ProducesResponseType(204), ProducesResponseType<ProblemDetails>(401)]
    public async Task<IActionResult> Salir(Salir solicitud, CancellationToken ct)
    {
        await bus.Send(solicitud, ct);
        return NoContent();
    }

    /// <summary>Solicita por correo un código de seis dígitos válido durante diez minutos.</summary>
    [HttpPost("forgot-password"), EnableRateLimiting("acceso")]
    [ProducesResponseType(202), ProducesResponseType<ProblemDetails>(503)]
    public async Task<IActionResult> SolicitarCodigo(SolicitarCodigo solicitud, CancellationToken ct)
    {
        await bus.Send(solicitud, ct);
        return Accepted();
    }

    /// <summary>Canjea el código por una autorización de restablecimiento de un solo uso.</summary>
    [HttpPost("verify-code"), EnableRateLimiting("acceso")]
    [ProducesResponseType<VerificacionDto>(200)]
    public Task<VerificacionDto> VerificarCodigo(VerificarCodigo solicitud, CancellationToken ct) => bus.Send(solicitud, ct);

    /// <summary>Define una nueva contraseña y revoca todas las sesiones.</summary>
    [HttpPost("reset-password"), EnableRateLimiting("acceso")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> RestablecerPassword(RestablecerPassword solicitud, CancellationToken ct)
    {
        await bus.Send(solicitud, ct);
        return NoContent();
    }
}
