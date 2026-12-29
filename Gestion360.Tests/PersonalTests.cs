using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using FluentAssertions;
using Gestion360.Application.Personal;
using Gestion360.Domain;
using Gestion360.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;
using static Gestion360.Tests.ComercioTests;
using static Gestion360.Tests.CuentasTests;

namespace Gestion360.Tests;

public sealed class PersonalTests
{
    [Fact]
    public void Agenda_ConservaDiasDeCobroQuincenalesYFinDeMes()
    {
        var febrero = new DateTime(2024, 2, 1);
        AgendaPersonal.FechasDelMes(febrero, 15, Frecuencia.Quincenal, TimeSpan.Zero).Select(x => x.Day).Should().Equal(15, 29);
        AgendaPersonal.Siguiente(new DateTime(2024, 1, 31), 31, Frecuencia.Mensual).Should().Be(new DateTime(2024, 2, 29));
        AgendaPersonal.Siguiente(new DateTime(2024, 2, 29), 31, Frecuencia.Mensual).Should().Be(new DateTime(2024, 3, 31));
        AgendaPersonal.Siguiente(febrero, 1, Frecuencia.PorProyecto).Should().BeNull();
    }

    [Fact]
    public async Task Dashboard_DemoConciliaMovimientosCalendarioYSeisMeses()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        var d = await Leer(await http.GetAsync("personal/dashboard?periodo=mes-actual"));
        var espacios = await Leer(await http.GetAsync("espacios/resumen"));
        d["ingresos"]!.GetValue<decimal>().Should().Be(3600);
        d["gastos"]!.GetValue<decimal>().Should().Be(espacios["personal"]!["gastosMes"]!.GetValue<decimal>());
        d["saldoCuentasPersonales"]!.GetValue<decimal>().Should().Be(espacios["personal"]!["saldo"]!.GetValue<decimal>());
        d["gastosHormiga"]!.GetValue<decimal>().Should().Be(239);
        d["gastosFijos"]!.GetValue<decimal>().Should().Be(1379.90m);
        d["distribucionPorCategoria"]!.AsArray().Should().HaveCount(7);
        d["comparativoSeisMeses"]!.AsArray().Should().HaveCount(6);
        d["proximosPagos"]!.AsArray().Should().NotBeEmpty();
        d["recomendaciones"]!.AsArray().Should().NotBeEmpty();
        var reportes = await Leer(await http.GetAsync("personal/reportes?periodo=ultimos-6-meses"));
        var mensual = reportes["mensual"]!.AsArray();
        mensual.Should().HaveCount(6);
        mensual.Sum(x => x!["ahorro"]!.GetValue<decimal>()).Should().Be(reportes["ahorroAcumulado"]!.GetValue<decimal>());
        reportes["comparativoPorCategoria"]!.AsArray().Should().HaveCount(7);
        reportes["mejorMes"]!["ahorro"]!.GetValue<decimal>().Should().Be(mensual.Max(x => x!["ahorro"]!.GetValue<decimal>()));
        var calendario = await Leer(await http.GetAsync("personal/calendario"));
        (calendario["gastos"]!.GetValue<decimal>() - calendario["gastosPrevistos"]!.GetValue<decimal>())
            .Should().Be(d["gastos"]!.GetValue<decimal>());
        (await http.GetAsync("personal/calendario?mes=13")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await http.GetAsync("personal/reportes?periodo=otro")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        foreach (var recurso in new[] { "ingresos", "gastos", "categorias", "recordatorios", "gastos-hormiga", "metas", "presupuestos" })
        {
            var pagina = await Leer(await http.GetAsync($"personal/{recurso}?page=1&pageSize=1"));
            pagina["items"]!.AsArray().Should().HaveCount(1);
        }
    }

    [Fact]
    public async Task Gasto_EditarCambiarCuentaYArchivarConciliandoSinDuplicar()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        var a = (await Abrir(http, "Personal", 100))["id"]!.GetValue<Guid>();
        var b = (await Abrir(http, "Personal", 50))["id"]!.GetValue<Guid>();
        var categoria = await Leer(await http.PostAsJsonAsync("personal/categorias", new { nombre = "Viajes", tipo = "Gasto", icono = "train" }));
        var categoriaId = categoria["id"]!.GetValue<Guid>();
        var c = $"personal/categorias/{categoriaId}";
        categoria["nombre"] = "Viajes cortos";
        await Leer(await http.PutAsJsonAsync(c, categoria));
        var gasto = await Leer(await http.PostAsJsonAsync("personal/gastos",
            new { descripcion = "Pasaje", tipo = "Variable", categoriaId, monto = 40, cuentaId = a }));
        var id = gasto["id"]!.GetValue<Guid>();
        var ruta = $"personal/gastos/{id}";
        async Task<decimal> Saldo(Guid cuenta) => (await Leer(await http.GetAsync($"cuentas/{cuenta}")))["saldo"]!.GetValue<decimal>();
        (await Saldo(a)).Should().Be(60);
        gasto["cuentaId"] = b;
        gasto["monto"] = 51;
        (await http.PutAsJsonAsync(ruta, gasto)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Saldo(a)).Should().Be(60);
        (await Saldo(b)).Should().Be(50);
        gasto["monto"] = 25.50m;
        await Leer(await http.PutAsJsonAsync(ruta, gasto));
        (await http.PutAsJsonAsync(ruta, gasto)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await Saldo(a)).Should().Be(100);
        (await Saldo(b)).Should().Be(24.50m);
        (await http.DeleteAsync(ruta)).EnsureSuccessStatusCode();
        (await http.GetAsync(ruta)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await Saldo(b)).Should().Be(50);
        (await http.PatchAsync(ruta + "/restaurar", null)).EnsureSuccessStatusCode();
        (await http.PatchAsync(ruta + "/restaurar", null)).EnsureSuccessStatusCode();
        (await Saldo(b)).Should().Be(24.50m);
        await using var db = api.Base();
        (await db.Set<MovimientoFinanciero>().CountAsync(m => m.GastoPersonalId == id && m.AnuladoEn == null)).Should().Be(1);
        var pagina = await Leer(await http.GetAsync($"personal/gastos?cuentaId={b}&categoriaId={categoriaId}&tipo=Variable&sortBy=monto&search=Pasaje"));
        pagina["totalItems"]!.GetValue<int>().Should().Be(1);
        (await http.PatchAsync(c + "/archivar", null)).EnsureSuccessStatusCode();
        (await http.PatchAsync(c + "/restaurar", null)).EnsureSuccessStatusCode();
        (await Leer(await http.GetAsync(c)))["nombre"]!.ToString().Should().Be("Viajes cortos");
    }

    [Fact]
    public async Task Ingreso_NoAdmiteCuentaComercialCategoriaErroneaNiOperacionesDeOtroUsuario()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        await using var db = api.Base();
        var negocio = await db.Set<Cuenta>().FirstAsync(x => x.Espacio == Espacio.Negocio);
        var personal = await db.Set<Cuenta>().AsNoTracking().FirstAsync(x => x.Espacio == Espacio.Personal);
        var gasto = await db.Set<CategoriaPersonal>().FirstAsync(x => x.Tipo == TipoCategoriaPersonal.Gasto);
        var otro = Guid.NewGuid();
        await using var ajena = api.Base(otro);
        var cuenta = new Cuenta { Nombre = "Ahorro ajeno", Espacio = Espacio.Personal };
        var ingreso = new IngresoPersonal { Nombre = "Privado", Monto = 5, CuentaId = cuenta.Id, Fecha = DateTime.UtcNow };
        ajena.AddRange(new Usuario { Id = otro, Nombre = "Otro", Correo = "otro@example.org", PasswordHash = "inactivo" }, cuenta, ingreso);
        await ajena.SaveChangesAsync();
        Task<HttpResponseMessage> Crear(Guid cuentaId, Guid? categoriaId = null) => http.PostAsJsonAsync("personal/ingresos",
            new { nombre = "Asesoría", tipo = "Variable", frecuencia = "PorProyecto", cuentaId, monto = 125, categoriaId });
        (await Crear(negocio.Id)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Crear(cuenta.Id)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Crear(personal.Id, gasto.Id)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await http.GetAsync($"personal/ingresos/{ingreso.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await http.DeleteAsync($"personal/ingresos/{ingreso.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        var datos = await Leer(await Crear(personal.Id));
        var ruta = $"personal/ingresos/{datos["id"]}";
        datos["monto"] = 150;
        await Leer(await http.PutAsJsonAsync(ruta, datos));
        (await db.Set<Cuenta>().AsNoTracking().SingleAsync(x => x.Id == personal.Id)).Saldo.Should().Be(personal.Saldo + 150);
        (await http.DeleteAsync(ruta)).EnsureSuccessStatusCode();
        (await db.Set<Cuenta>().AsNoTracking().SingleAsync(x => x.Id == personal.Id)).Saldo.Should().Be(personal.Saldo);
        (await ajena.Set<Cuenta>().AsNoTracking().SingleAsync()).Saldo.Should().Be(0);
    }

    [Fact]
    public async Task Calendario_ProyectaQuincenasYAvisosSinCargarLaCuenta()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        var cuentaId = (await Abrir(http, "Personal", 100))["id"]!.GetValue<Guid>();
        var fecha = new DateTimeOffset(DateTimeOffset.UtcNow.Year + 2, 1, 15, 23, 30, 0, TimeSpan.FromHours(-5));
        var ingreso = await Leer(await http.PostAsJsonAsync("personal/ingresos",
            new { nombre = "Quincena", tipo = "Fijo", frecuencia = "Quincenal", fecha, diaCobro = 15, monto = 250, cuentaId }));
        var aviso = await Leer(await http.PostAsJsonAsync("personal/recordatorios", new
        { titulo = "Asegurar el auto", monto = 99, fecha = fecha.AddDays(16), frecuencia = "Mensual" }));
        var ruta = $"personal/recordatorios/{aviso["id"]}";
        aviso["detalle"] = "Renovar";
        await Leer(await http.PutAsJsonAsync(ruta, aviso));
        var calendario = await Leer(await http.GetAsync($"personal/calendario?anio={fecha.Year}&mes=2"));
        var eventos = calendario["dias"]!.AsArray().SelectMany(d => d!["eventos"]!.AsArray()).ToList();
        eventos.Count(e => e!["id"]!.ToString() == ingreso["id"]!.ToString()).Should().Be(2);
        var evento = eventos.Single(e => e!["id"]!.ToString() == aviso["id"]!.ToString())!;
        evento["fecha"]!.GetValue<DateTime>().Should().Be(fecha.AddDays(16).AddMonths(1).UtcDateTime);
        (await Leer(await http.GetAsync($"cuentas/{cuentaId}")))["saldo"]!.GetValue<decimal>().Should().Be(100);
        (await http.DeleteAsync(ruta)).EnsureSuccessStatusCode();
        (await http.GetAsync(ruta)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await http.PatchAsync(ruta + "/restaurar", null)).EnsureSuccessStatusCode();
        (await Leer(await http.GetAsync(ruta)))["detalle"]!.ToString().Should().Be("Renovar");
    }

    [Fact]
    public async Task Recurrencia_PagaUnaVezConFechaDeLimaYConservaElOriginal()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        var cuentaId = (await Abrir(http, "Personal", 100))["id"]!.GetValue<Guid>();
        await using var db = api.Base();
        var categoriaId = await db.Set<CategoriaPersonal>().Where(x => x.Tipo == TipoCategoriaPersonal.Gasto).Select(x => x.Id).FirstAsync();
        var fecha = new DateTimeOffset(2024, 1, 31, 23, 45, 0, TimeSpan.FromHours(-5));
        var gasto = await Leer(await http.PostAsJsonAsync("personal/gastos", new
        { categoriaId, cuentaId, descripcion = "Plan", tipo = "Fijo", monto = 20, frecuencia = "Mensual", fecha, diaPago = 31 }));
        var id = gasto["id"]!.GetValue<Guid>();
        var vencimiento = gasto["proximaEjecucion"]!.GetValue<DateTime>();
        vencimiento.Should().Be(fecha.AddMonths(1).UtcDateTime);
        async Task<bool> Ejecutar()
        {
            await using var datos = new Datos(api.Base());
            var pagos = new PagosPersonales(datos, api.Reloj);
            bool resultado = false;
            await datos.EnTransaccion(async () => resultado = await pagos.Handle(
                new EjecutarPagoPersonal(TipoMovimiento.Egreso, id, vencimiento), default), default);
            return resultado;
        }
        (await Ejecutar()).Should().BeTrue();
        (await Ejecutar()).Should().BeFalse();
        (await db.Set<Cuenta>().SingleAsync(c => c.Id == cuentaId)).Saldo.Should().Be(60);
        (await db.Set<GastoPersonal>().SingleAsync(g => g.Id == id)).ProximaEjecucion.Should().Be(fecha.AddMonths(2).UtcDateTime);
        (await db.Set<GastoPersonal>().SingleAsync(g => g.OrigenId == id)).Monto.Should().Be(20);
    }

    [Fact]
    public async Task Ingreso_CorregirTrasGastarParteRespetaSaldoNetoYGuardaAmbosSaldos()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        var cuentaId = (await Abrir(http, "Personal", 0))["id"]!.GetValue<Guid>();
        var ingreso = await Leer(await http.PostAsJsonAsync("personal/ingresos",
            new { nombre = "Salario", tipo = "Fijo", cuentaId, monto = 200 }));
        await using var db = api.Base();
        var categoriaId = await db.Set<CategoriaPersonal>().Where(c => c.Tipo == TipoCategoriaPersonal.Gasto).Select(c => c.Id).FirstAsync();
        await Leer(await http.PostAsJsonAsync("personal/gastos", new
        { descripcion = "Alquiler", cuentaId, categoriaId, tipo = "Fijo", monto = 160 }));
        var ruta = $"personal/ingresos/{ingreso["id"]}";
        ingreso["monto"] = 150;
        (await http.PutAsJsonAsync(ruta, ingreso)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        ingreso["monto"] = 180;
        await Leer(await http.PutAsJsonAsync(ruta, ingreso));
        var movimientos = await db.Set<MovimientoFinanciero>().Where(m => m.CuentaId == cuentaId).ToListAsync();
        movimientos.Should().HaveCount(4);
        movimientos.Single(m => m.Origen == OrigenMovimiento.IngresoPersonal && m.AnuladoEn == null).SaldoResultante.Should().Be(220);
        movimientos.Single(m => m.Origen == OrigenMovimiento.Anulacion).SaldoResultante.Should().Be(20);
        (await db.Set<Cuenta>().SingleAsync(c => c.Id == cuentaId)).Saldo.Should().Be(20);
    }

    [Fact]
    public async Task RestaurarTrasElVencimiento_NoDuplicaElCargoEnElCalendario()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        var cuentaId = (await Abrir(http, "Personal", 100))["id"]!.GetValue<Guid>();
        await using var db = api.Base();
        var categoriaId = await db.Set<CategoriaPersonal>().Where(c => c.Tipo == TipoCategoriaPersonal.Gasto).Select(c => c.Id).FirstAsync();
        var fecha = api.Reloj.GetUtcNow().ToOffset(TimeSpan.FromHours(-5)).AddMinutes(1);
        var gasto = await Leer(await http.PostAsJsonAsync("personal/gastos", new
        { descripcion = "Cine", cuentaId, categoriaId, tipo = "Variable", monto = 35, fecha }));
        var ruta = $"personal/gastos/{gasto["id"]}";
        (await http.DeleteAsync(ruta)).EnsureSuccessStatusCode();
        api.Reloj.Adelanto = TimeSpan.FromMinutes(2);
        (await http.PatchAsync(ruta + "/restaurar", null)).EnsureSuccessStatusCode();
        var calendario = await Leer(await http.GetAsync($"personal/calendario?anio={fecha.Year}&mes={fecha.Month}"));
        var eventos = calendario["dias"]!.AsArray().SelectMany(x => x!["eventos"]!.AsArray());
        eventos.Single(e => e!["id"]!.ToString() == gasto["id"]!.ToString())!["estado"]!.ToString().Should().Be("Registrado");
        (await db.Set<Cuenta>().SingleAsync(c => c.Id == cuentaId)).Saldo.Should().Be(65);
    }
}
