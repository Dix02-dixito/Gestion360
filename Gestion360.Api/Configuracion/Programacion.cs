using Gestion360.Application;
using Gestion360.Application.Tareas;
using Gestion360.Domain;
using Gestion360.Infrastructure.Persistencia;
using Hangfire;
using Hangfire.SqlServer;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Gestion360.Api.Configuracion;

internal static class Programacion
{
    public static void AgregarTareas(this IServiceCollection servicios, string conexion, bool activar)
    {
        servicios.AddScoped<IdentidadTarea>();
        servicios.AddScoped<TareasProgramadas>();
        if (!activar) return;
        servicios.AddHangfire(config => config.SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer().UseRecommendedSerializerSettings()
            .UseSqlServerStorage(conexion, new SqlServerStorageOptions
            {
                QueuePollInterval = TimeSpan.FromSeconds(15),
                SlidingInvisibilityTimeout = TimeSpan.FromMinutes(5),
                UseRecommendedIsolationLevel = true
            }));
        servicios.AddHangfireServer(o => o.WorkerCount = 2);
        servicios.AddHostedService<RegistroTareas>();
    }
}

internal sealed class IdentidadTarea
{
    public Guid? UsuarioId { get; set; }
}

internal sealed class RegistroTareas(IRecurringJobManager gestor) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        var opciones = new RecurringJobOptions { TimeZone = TimeZoneInfo.FindSystemTimeZoneById("America/Lima") };
        void Registrar(string nombre, Proceso proceso, string cron) =>
            gestor.AddOrUpdate<TareasProgramadas>(nombre, x => x.Ejecutar(proceso, CancellationToken.None), cron, opciones);
        Registrar("stock", Proceso.Stock, Cron.Hourly());
        Registrar("agenda", Proceso.Agenda, Cron.Daily(8));
        Registrar("recurrencias-mensuales", Proceso.Recurrencias, Cron.Monthly(1, 0));
        // Los vencimientos a mitad de mes y los cargos con saldo insuficiente se revisan también cada hora.
        Registrar("vencimientos-pendientes", Proceso.Recurrencias, Cron.Hourly(5));
        return Task.CompletedTask;
    }
    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

/// <summary>Procesa cada administrador en ámbitos independientes y respeta las transacciones de MediatR.</summary>
public sealed class TareasProgramadas(GestionDbContext directorio, IServiceScopeFactory ambitos, TimeProvider reloj,
    ILogger<TareasProgramadas> log)
{
    /// <summary>Enumera exclusivamente los identificadores activos para la ejecución interna.</summary>
    [DisableConcurrentExecution(300)]
    [AutomaticRetry(Attempts = 3)]
    public async Task Ejecutar(Proceso proceso, CancellationToken ct)
    {
        var ids = await directorio.Set<Usuario>().IgnoreQueryFilters(["Usuario"]).AsNoTracking()
            .Where(x => x.Estado == EstadoRegistro.Activo).Select(x => x.Id).ToListAsync(ct);
        var errores = new List<Exception>();
        foreach (var id in ids)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                if (proceso == Proceso.Recurrencias) await Pagar(id, ct);
                else await Enviar(id, new GenerarAvisos(proceso), ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Falló el proceso {Proceso} del administrador {Administrador}", proceso, id);
                errores.Add(ex);
            }
        }
        if (errores.Count != 0) throw new AggregateException(errores);
    }

    private async Task<T> Enviar<T>(Guid usuario, IRequest<T> solicitud, CancellationToken ct)
    {
        await using var ambito = ambitos.CreateAsyncScope();
        var servicios = ambito.ServiceProvider;
        servicios.GetRequiredService<IdentidadTarea>().UsuarioId = usuario;
        return await servicios.GetRequiredService<ISender>().Send(solicitud, ct);
    }

    private async Task Pagar(Guid id, CancellationToken ct)
    {
        var consulta = new BuscarVencimientos(reloj.GetUtcNow().UtcDateTime);
        var intentados = new HashSet<Vencimiento>();
        while (true)
        {
            var pendientes = await Enviar(id, consulta, ct);
            var nuevos = pendientes.Where(intentados.Add).ToList();
            if (nuevos.Count == 0) return;
            foreach (var pago in nuevos)
            {
                try
                {
                    await Enviar(id, pago.Comando(), ct);
                }
                catch (ErrorApi ex) when (ex.Estado is 400 or 404 or 409)
                {
                    log.LogWarning("Vencimiento {Vencimiento} pendiente para el siguiente ciclo. Estado {Estado}", pago.Id, ex.Estado);
                }
            }
        }
    }
}
