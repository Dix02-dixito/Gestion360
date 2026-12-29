using System.Net.Http.Json;
using FluentAssertions;
using Gestion360.Api.Configuracion;
using Gestion360.Application.Tareas;
using Gestion360.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Gestion360.Tests;

public sealed class TareasTests
{
    private static async Task Ejecutar(ApiPruebas api, Proceso proceso)
    {
        await using var scope = api.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<TareasProgramadas>().Ejecutar(proceso, default);
    }

    [Fact]
    public async Task Alertas_DistinguenAdministradoresRespetanPreferenciasYEvitanRepeticiones()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await using var db = api.Base();
        var materia = await db.Set<MateriaPrima>().FirstAsync();
        materia.StockMinimo = materia.Stock + 1;
        var pedido = await db.Set<Pedido>().FirstAsync(p => p.Situacion == EstadoPedido.Pendiente);
        pedido.FechaEntrega = api.Reloj.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync();
        var otro = Guid.NewGuid();
        await using var segunda = api.Base(otro);
        var avisos = new Preferencias { Notificaciones = false };
        segunda.AddRange(new Usuario { Id = otro, Nombre = "Laura", Correo = "laura@example.org", PasswordHash = "inactivo" },
            avisos, new MateriaPrima { Nombre = "Hilo de algodón", Unidad = UnidadMedida.m, StockMinimo = 2, Costo = 5 });
        await segunda.SaveChangesAsync();
        await Ejecutar(api, Proceso.Stock);
        await Ejecutar(api, Proceso.Agenda);
        var primera = await db.Set<Notificacion>().Where(n => n.ClaveAviso != null).ToListAsync();
        primera.Should().Contain(n => n.Ruta.Contains(materia.Id.ToString()));
        primera.Should().Contain(n => n.Tipo == TipoNotificacion.Entrega && n.Ruta.Contains(pedido.Id.ToString()));
        primera.Should().Contain(n => n.Tipo == TipoNotificacion.Presupuesto && n.Espacio == Espacio.Personal);
        primera.Should().Contain(n => n.Tipo == TipoNotificacion.Recordatorio);
        primera.Should().NotContain(n => n.Detalle.Contains("Hilo de algodón"));
        (await segunda.Set<Notificacion>().CountAsync()).Should().Be(0);
        avisos.Notificaciones = true;
        await segunda.SaveChangesAsync();
        await Ejecutar(api, Proceso.Stock);
        await Ejecutar(api, Proceso.Agenda);
        (await db.Set<Notificacion>().CountAsync(n => n.ClaveAviso != null)).Should().Be(primera.Count);
        var aviso = await segunda.Set<Notificacion>().SingleAsync();
        aviso.Detalle.Should().Contain("Hilo de algodón");
        aviso.CreatedBy.Should().Be(otro);
    }

    [Fact]
    public async Task Recurrencias_ProcesanAmbosEspaciosUnaVezYReintentanSiFaltanFondos()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        var cuenta = (await CuentasTests.Abrir(http, "Personal", 20))["id"]!.GetValue<Guid>();
        await using var db = api.Base();
        var categoria = await db.Set<CategoriaPersonal>().FirstAsync(x => x.Tipo == TipoCategoriaPersonal.Gasto);
        var fecha = api.Reloj.GetUtcNow().AddHours(1);
        var registro = await ComercioTests.Leer(await http.PostAsJsonAsync("personal/gastos", new
        { descripcion = "Seguro", monto = 30, tipo = "Fijo", cuentaId = cuenta, categoriaId = categoria.Id, fecha, frecuencia = "Mensual" }));
        var id = registro["id"]!.GetValue<Guid>();
        var regla = await db.Set<MovimientoFinanciero>().AsNoTracking().FirstAsync(m => m.Recurrente && m.AnuladoEn == null);
        api.Reloj.Adelanto = TimeSpan.FromHours(2);
        await Ejecutar(api, Proceso.Recurrencias);
        (await db.Set<MovimientoFinanciero>().CountAsync(m => m.GastoPersonalId == id)).Should().Be(0);
        var origen = await db.Set<Cuenta>().SingleAsync(x => x.Id == cuenta);
        origen.AplicarMonto(TipoMovimiento.Ingreso, 150);
        await db.SaveChangesAsync();
        api.Reloj.Adelanto = fecha.AddMonths(1).AddHours(1) - DateTimeOffset.UtcNow;
        await Ejecutar(api, Proceso.Recurrencias);
        await Ejecutar(api, Proceso.Recurrencias);
        (await db.Set<Cuenta>().AsNoTracking().SingleAsync(x => x.Id == cuenta)).Saldo.Should().Be(110);
        (await db.Set<MovimientoFinanciero>().CountAsync(m => m.GastoPersonalId == id)).Should().Be(1);
        (await db.Set<GastoPersonal>().CountAsync(g => g.OrigenId == id)).Should().Be(1);
        (await db.Set<MovimientoFinanciero>().CountAsync(m => m.MovimientoOrigenId == regla.Id &&
            m.Fecha == regla.ProximaEjecucion)).Should().Be(1);
    }
}
