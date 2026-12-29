using System.Text.Json;
using FluentValidation;
using Gestion360.Application;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Gestion360.Api.Configuracion;

internal sealed class Problemas(ILogger<Problemas> logger) : IExceptionHandler
{
    private static string Campo(string clave) => JsonNamingPolicy.CamelCase.ConvertName(clave.TrimStart('$', '.'));

    public static IActionResult ModeloInvalido(ActionContext contexto)
    {
        var errores = contexto.ModelState.Where(p => p.Value?.Errors.Count > 0)
            .GroupBy(p => Campo(p.Key)).ToDictionary(g => g.Key, _ => new[] { "El valor es obligatorio o no tiene el formato correcto." });
        var resultado = new BadRequestObjectResult(new ValidationProblemDetails(errores)
        {
            Status = 400,
            Title = "Revisa los campos indicados.",
            Instance = contexto.HttpContext.Request.Path
        });
        resultado.ContentTypes.Add("application/problem+json");
        return resultado;
    }

    public static Task Responder(HttpContext http, int estado, string? detalle = null,
        IDictionary<string, object?>? extras = null)
    {
        var titulo = estado switch
        {
            400 => "Revisa los campos indicados.",
            401 => "Se requiere una sesión válida.",
            403 => "No tienes acceso a este recurso.",
            404 => "Recurso no encontrado.",
            405 => "Método no permitido.",
            409 => "Conflicto al guardar.",
            413 => "El archivo supera el tamaño permitido.",
            415 => "Formato no admitido.",
            423 => "Cuenta bloqueada temporalmente.",
            429 => "Demasiados intentos.",
            503 => "Servicio no disponible.",
            _ => "No se pudo completar la solicitud."
        };
        return Results.Problem(statusCode: estado, title: titulo, detail: detalle,
            instance: http.Request.Path, extensions: extras).ExecuteAsync(http);
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext contexto, Exception error, CancellationToken ct)
    {
        var extras = new Dictionary<string, object?>();
        var problema = error switch
        {
            ErrorApi e => e,
            ValidationException => new ErrorApi(400, "Hay campos inválidos."),
            DbUpdateConcurrencyException => ErrorApi.Conflicto(),
            DbUpdateException { InnerException: SqlException { Number: 2601 or 2627 } } =>
                new ErrorApi(409, "Ya existe un registro con estos datos."),
            UnauthorizedAccessException => new ErrorApi(403, "Operación no autorizada."),
            BadHttpRequestException e => new ErrorApi(e.StatusCode, "Solicitud no válida."),
            _ => new ErrorApi(500, "Ocurrió un error interno.")
        };
        if (problema.Estado == 500) logger.LogError(error, "Error al procesar {Ruta}", contexto.Request.Path);
        if (error is ValidationException validacion)
            extras["errors"] = validacion.Errors.GroupBy(e => Campo(e.PropertyName))
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray());
        if (problema.Campo != null)
            extras["errors"] = new Dictionary<string, string[]> { [problema.Campo] = [problema.Message] };
        if (problema.IntentosRestantes != null) extras["intentosRestantes"] = problema.IntentosRestantes;
        await Responder(contexto, problema.Estado, problema.Message, extras);
        return true;
    }
}
