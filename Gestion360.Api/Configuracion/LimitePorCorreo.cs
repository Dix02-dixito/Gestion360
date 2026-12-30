using System.Threading.RateLimiting;
using Gestion360.Application.Acceso;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Gestion360.Api.Configuracion;

/// <summary>Separa los intentos de familiares en la misma red después del enlace del modelo.</summary>
internal sealed class LimitePorCorreo : IAsyncActionFilter, IAsyncDisposable
{
    private readonly PartitionedRateLimiter<(string Red, string Correo)> _limites =
        PartitionedRateLimiter.Create<(string, string), (string, string)>(clave =>
            RateLimitPartition.GetFixedWindowLimiter(clave, _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(15),
                QueueLimit = 0
            }));

    public async Task OnActionExecutionAsync(ActionExecutingContext contexto, ActionExecutionDelegate siguiente)
    {
        var correo = contexto.ActionArguments.Values.OfType<Login>().Single().Correo ?? "";
        var http = contexto.HttpContext;
        var red = http.Connection.RemoteIpAddress?.ToString() ?? "local";
        var normalizado = correo.Length > 254 ? "" : correo.Trim().ToLowerInvariant();
        using var permiso = _limites.AttemptAcquire((red, normalizado));
        if (permiso.IsAcquired)
        {
            await siguiente();
            return;
        }

        if (permiso.TryGetMetadata(MetadataName.RetryAfter, out var espera))
            http.Response.Headers.RetryAfter = Math.Ceiling(espera.TotalSeconds).ToString();
        contexto.Result = new EmptyResult();
        await Problemas.Responder(http, 429, "Se alcanzó el límite de 5 intentos en 15 minutos.");
    }

    public ValueTask DisposeAsync() => _limites.DisposeAsync();
}
