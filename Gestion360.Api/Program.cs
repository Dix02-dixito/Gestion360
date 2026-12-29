using Gestion360.Application.Comercio;
using Gestion360.Infrastructure.Documentos;
using System.Security.Claims;
using Serilog;
using Serilog.Events;
using Gestion360.Api.Configuracion;
using Scalar.AspNetCore;
using FluentValidation;
using System.Text.Json.Serialization;
using Gestion360.Application;
using Gestion360.Infrastructure.Persistencia;
using Gestion360.Infrastructure.Seed;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var conexion = builder.Configuration.GetConnectionString("Gestion360")
    ?? throw new InvalidOperationException("Define ConnectionStrings__Gestion360 para usar SQL Server.");

builder.Services.AddSerilog((_, log) =>
{
    log.MinimumLevel.Information().MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
        .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Information)
        .Enrich.FromLogContext().WriteTo.Console();
    if (builder.Configuration.GetValue("Logs:Archivo", true))
        log.WriteTo.File(Path.Combine(builder.Configuration["Logs:Ruta"] ?? "logs", "gestion360-.log"),
            rollingInterval: RollingInterval.Day, retainedFileCountLimit: 14, fileSizeLimitBytes: 20_000_000, rollOnFileSizeLimit: true);
});
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AgregarTareas(conexion, !args.Contains("--migrar") && !args.Contains("--demo") &&
    builder.Configuration.GetValue("Hangfire:Activo", !builder.Environment.IsDevelopment()));
builder.AgregarAcceso(args.Contains("--migrar") || args.Contains("--demo"));
builder.Services.AgregarDocumentacion();
builder.Services.AddExceptionHandler<Problemas>();
ValidatorOptions.Global.LanguageManager.Culture = new System.Globalization.CultureInfo("es");
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped(sp =>
{
    var contexto = sp.GetRequiredService<IHttpContextAccessor>().HttpContext;
    if (contexto == null) return new UsuarioActual(sp.GetRequiredService<IdentidadTarea>().UsuarioId);
    var principal = contexto.User;
    var claim = principal?.FindFirstValue("sub");
    return new UsuarioActual(principal?.Identity?.IsAuthenticated == true && Guid.TryParse(claim, out var id) ? id : null);
});
builder.Services.AgregarAplicacion();
QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;
builder.Services.AddSingleton<IComprobantes, Comprobantes>();
builder.Services.AddSingleton<Gestion360.Application.Exportaciones.IGeneradorInformes, GeneradorInformes>();
builder.Services.AddSingleton<IExcelProductos, ExcelProductos>();
builder.Services.AddDbContext<GestionDbContext>(db => db.UseSqlServer(conexion));
builder.Services.AddHealthChecks().AddDbContextCheck<GestionDbContext>();
builder.Services.AddControllers().ConfigureApiBehaviorOptions(o =>
{
    o.InvalidModelStateResponseFactory = Problemas.ModeloInvalido;
    o.SuppressMapClientErrors = true;
}).AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.AddProblemDetails();
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
{
    policy.WithOrigins("http://localhost:4200");
    if (builder.Configuration["Cors:OrigenProduccion"] is { Length: > 0 } origen)
        policy.WithOrigins(origen);
    policy.AllowAnyMethod().AllowAnyHeader().WithExposedHeaders("Content-Disposition");
}));

var app = builder.Build();
var demo = args.Contains("--demo");
if (demo && !app.Environment.IsDevelopment())
    throw new InvalidOperationException("Los datos demo solo se permiten en Development.");

if (args.Contains("--migrar") || demo)
{
    await using var scope = app.Services.CreateAsyncScope();
    var services = scope.ServiceProvider;
    var db = services.GetRequiredService<GestionDbContext>();
    var token = app.Lifetime.ApplicationStopping;
    await db.Database.MigrateAsync(token);
    if (demo)
    {
        var creado = await DatosDemo.CargarAsync(services.GetRequiredService<DbContextOptions<GestionDbContext>>(),
            services.GetRequiredService<TimeProvider>(), token);
        app.Logger.LogInformation("Datos demo creados en esta ejecución: {Creado}", creado);
    }
    return;
}

app.UseSerilogRequestLogging();
app.UseExceptionHandler();
app.UseStatusCodePages(ctx => Problemas.Responder(ctx.HttpContext, ctx.HttpContext.Response.StatusCode));
app.UseRouting();
app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseSwagger();
app.MapScalarApiReference("/docs", options => options.WithOpenApiRoutePattern("/swagger/{documentName}/swagger.json"));
app.MapControllers();
app.MapHealthChecks("/health");
await app.RunAsync();

/// <summary>Punto de entrada para las pruebas de integración.</summary>
public partial class Program;
