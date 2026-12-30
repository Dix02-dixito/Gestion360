using Gestion360.Application.Abastecimiento;
using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;
using Gestion360.Application;
using Gestion360.Application.Acceso;
using Gestion360.Application.Archivos;
using Gestion360.Infrastructure.Archivos;
using Gestion360.Infrastructure.Persistencia;
using Gestion360.Infrastructure.Servicios;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace Gestion360.Api.Configuracion;

internal static class Servicios
{
    public static void AgregarAcceso(this WebApplicationBuilder builder, bool inicializando)
    {
        var config = builder.Configuration;
        var services = builder.Services;
        var clave = config["Jwt:Clave"];
        if (string.IsNullOrWhiteSpace(clave) && (inicializando || builder.Environment.IsDevelopment()))
            clave = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
        if (string.IsNullOrWhiteSpace(clave) || Encoding.UTF8.GetByteCount(clave) < 32)
            throw new InvalidOperationException("Configura Jwt__Clave con al menos 32 bytes aleatorios.");
        var jwt = new OpcionesJwt(config["Jwt:Emisor"] ?? "Gestion360.Api",
            config["Jwt:Audiencia"] ?? "Gestion360.Angular", Encoding.UTF8.GetBytes(clave));
        services.AddSingleton(jwt);
        services.AddSingleton<ISeguridad, Seguridad>();
        services.AddScoped<IDatos, Datos>();
        services.AddScoped<IDatosAcceso, DatosAcceso>();
        services.AddSingleton(config.GetSection("Smtp").Get<OpcionesSmtp>() ?? new OpcionesSmtp());
        services.AddSingleton<ICorreo, CorreoSmtp>();
        services.AddSingleton<IProcesadorImagen, ProcesadorImagen>();
        services.AddSingleton<IValidadorPdf, ValidadorPdf>();
        services.AddSingleton<IFileStorage>(new AlmacenLocal(Path.GetFullPath(
            config["Storage:Ruta"] ?? "wwwroot/uploads", builder.Environment.ContentRootPath)));

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
        {
            o.MapInboundClaims = false;
            o.IncludeErrorDetails = false;
            o.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = jwt.Emisor,
                ValidateAudience = true,
                ValidAudience = jwt.Audiencia,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero,
                RequireExpirationTime = true,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(jwt.Clave),
                ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                NameClaimType = "sub",
                RoleClaimType = "role"
            };
            o.Events = new JwtBearerEvents
            {
                OnTokenValidated = async contexto =>
                {
                    var acceso = contexto.HttpContext.RequestServices.GetRequiredService<IDatosAcceso>();
                    if (!Guid.TryParse(contexto.Principal?.FindFirst("sub")?.Value, out var id) ||
                        !Guid.TryParse(contexto.Principal?.FindFirst("sid")?.Value, out var familia) ||
                        !await acceso.Vigente(id, familia, contexto.HttpContext.RequestAborted))
                        contexto.Fail("Sesión revocada.");
                }
            };
        });
        services.AddAuthorization();
        services.AddSingleton<LimitePorCorreo>();
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = 429;
            // El límite de red se aplica antes de leer la solicitud y limita las particiones por correo.
            void LimitarRed(string politica, int limite) => options.AddPolicy(politica, contexto =>
            {
                var llave = $"{contexto.Connection.RemoteIpAddress}:{contexto.GetEndpoint()?.DisplayName}";
                return RateLimitPartition.GetFixedWindowLimiter(llave, _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = limite,
                    Window = TimeSpan.FromMinutes(15),
                    QueueLimit = 0
                });
            });
            LimitarRed("acceso", 5);
            LimitarRed("red-compartida", 30);
            options.OnRejected = async (contexto, _) =>
            {
                var http = contexto.HttpContext;
                if (contexto.Lease.TryGetMetadata(MetadataName.RetryAfter, out var espera))
                    http.Response.Headers.RetryAfter = Math.Ceiling(espera.TotalSeconds).ToString();
                await Problemas.Responder(http, 429, "Se alcanzó el límite de solicitudes de esta red. Vuelve a intentarlo más tarde.");
            };
        });
    }
}
