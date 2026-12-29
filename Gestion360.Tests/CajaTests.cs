using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using FluentAssertions;
using Gestion360.Application.Finanzas;
using Gestion360.Domain;
using Gestion360.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;
using static Gestion360.Tests.ComercioTests;
using static Gestion360.Tests.CuentasTests;

namespace Gestion360.Tests;

public sealed class CajaTests
{
    [Fact]
    public async Task Arqueo_DetectaFaltanteSinAlterarSaldoYPreservaHistorial()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        var cuenta = await Abrir(http, "Negocio", 250);
        var cuentaId = cuenta["id"]!.GetValue<Guid>();
        var datos = new { cuentaId, contado = 240.35m, observacion = "Turno de tarde", rowVersion = cuenta["rowVersion"] };
        var cierre = await Leer(await http.PostAsJsonAsync("caja/cierre", datos));
        cierre["esperado"]!.GetValue<decimal>().Should().Be(250);
        cierre["diferencia"]!.GetValue<decimal>().Should().Be(-9.65m);
        (await http.PostAsJsonAsync("caja/cierre", datos)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await http.PostAsJsonAsync("caja/cierre", new { cuentaId, contado = -1 })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Leer(await http.GetAsync($"cuentas/{cuentaId}")))["saldo"]!.GetValue<decimal>().Should().Be(250);
        var lista = await Leer(await http.GetAsync($"caja/cierres?cuentaId={cuentaId}&sortBy=diferencia&search=tarde&periodo=mes-actual"));
        lista["totalItems"]!.GetValue<int>().Should().Be(1);
        lista["items"]![0]!["diferencia"]!.GetValue<decimal>().Should().Be(-9.65m);
    }

    [Fact]
    public async Task Categoria_MovimientoConComprobanteReversionYArchivado()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        await using var db = api.Base();
        var cuentaId = (await Abrir(http, "Negocio", 50))["id"]!.GetValue<Guid>();
        var categoria = await Leer(await http.PostAsJsonAsync("finanzas/categorias", new { nombre = "Embalajes", tipo = "Egreso" }));
        var categoriaId = categoria["id"]!.GetValue<Guid>();
        var ruta = $"finanzas/categorias/{categoriaId}";
        categoria["nombre"] = "Embalaje local";
        await Leer(await http.PutAsJsonAsync(ruta, categoria));
        (await http.PostAsJsonAsync("finanzas/categorias", new { nombre = "embalaje local", tipo = "Egreso" }))
            .StatusCode.Should().Be(HttpStatusCode.Conflict);
        using var form = new MultipartFormDataContent();
        var venta = await db.Set<Venta>().Select(x => x.Id).FirstAsync();
        form.Add(new ByteArrayContent(await http.GetByteArrayAsync($"ventas/{venta}/comprobante")), "archivo", "recibo.pdf");
        var adjunto = await Leer(await http.PostAsync("finanzas/comprobantes", form));
        Task<HttpResponseMessage> Registrar(string tipo, decimal monto) => http.PostAsJsonAsync("finanzas/movimientos",
            new { cuentaId, categoriaId, tipo, descripcion = "Cajas", monto, comprobanteId = adjunto["id"], recurrente = true });
        (await Registrar("Ingreso", 5)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Registrar("Egreso", 51)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Registrar("Egreso", 1.015m)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var m = await Leer(await Registrar("Egreso", 12.75m));
        m["comprobanteId"]!.ToString().Should().Be(adjunto["id"]!.ToString());
        m["saldoResultante"]!.GetValue<decimal>().Should().Be(37.25m);
        m["proximaEjecucion"].Should().NotBeNull();
        var ficha = await Leer(await http.GetAsync(ruta));
        ficha["acumuladoMes"]!.GetValue<decimal>().Should().Be(12.75m);
        ficha["participacionPorcentaje"]!.GetValue<decimal>().Should().BePositive();
        ficha["tipo"] = "Ingreso";
        (await http.PutAsJsonAsync(ruta, ficha)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await http.DeleteAsync(ruta)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        var pagina = await Leer(await http.GetAsync("finanzas/categorias?search=Embalaje&tipo=Egreso&sortBy=tipo"));
        pagina["totalItems"]!.GetValue<int>().Should().Be(1);
        var filtro = $"caja/movimientos?cuentaId={cuentaId}&categoriaId={categoriaId}&tipo=Egreso&estado=Vigente&search=Cajas&sortBy=monto";
        (await Leer(await http.GetAsync(filtro)))["totalItems"]!.GetValue<int>().Should().Be(1);
        var resumen = await Leer(await http.GetAsync($"caja/resumen?cuentaId={cuentaId}"));
        resumen["saldoInicial"]!.GetValue<decimal>().Should().Be(50);
        resumen["flujoDiario"]![0]!["flujoNeto"]!.GetValue<decimal>().Should().Be(-12.75m);
        var id = m["id"];
        await Leer(await http.PatchAsync($"finanzas/movimientos/{id}/detener-recurrencia", null));
        (await http.PatchAsync(ruta + "/archivar", null)).EnsureSuccessStatusCode();
        var anulado = await Leer(await http.PostAsync($"caja/movimientos/{id}/anular", null));
        anulado["estado"]!.ToString().Should().Be("Anulado");
        (await http.PostAsync($"caja/movimientos/{id}/anular", null)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        var reversion = await Leer(await http.GetAsync($"caja/movimientos?cuentaId={cuentaId}&estado=Reversion"));
        reversion["items"]![0]!["saldoResultante"]!.GetValue<decimal>().Should().Be(50);
        (await http.PatchAsync(ruta + "/restaurar", null)).EnsureSuccessStatusCode();
        (await Leer(await http.GetAsync(ruta)))["acumuladoMes"]!.GetValue<decimal>().Should().Be(0);
    }

    [Fact]
    public async Task Recurrencia_RecuperaDia31EnLimaYNoDuplicaEjecucion()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        await using var db = api.Base();
        var cuentaId = (await Abrir(http, "Negocio", 100))["id"]!.GetValue<Guid>();
        var categoriaId = await db.Set<CategoriaFinanciera>().Where(c => c.Tipo == TipoMovimiento.Egreso).Select(x => x.Id).FirstAsync();
        var fecha = new DateTimeOffset(2024, 1, 31, 23, 30, 0, TimeSpan.FromHours(-5));
        var datos = new { cuentaId, categoriaId, monto = 20, descripcion = "Servicio", fecha, tipo = "Egreso", recurrente = true };
        var m = await Leer(await http.PostAsJsonAsync("finanzas/movimientos", datos));
        var id = m["id"]!.GetValue<Guid>();
        var vencimiento = m["proximaEjecucion"]!.GetValue<DateTime>();
        vencimiento.Should().Be(fecha.AddMonths(1).UtcDateTime);
        async Task<bool> Ejecutar()
        {
            await using var datos = new Datos(api.Base());
            var servicio = new OperacionesCaja(datos, api.Reloj);
            bool ejecutado = false;
            await datos.EnTransaccion(async () =>
                ejecutado = await servicio.Handle(new EjecutarRecurrencia(id, vencimiento), default), default);
            return ejecutado;
        }
        (await Ejecutar()).Should().BeTrue();
        (await Ejecutar()).Should().BeFalse();
        (await db.Set<MovimientoFinanciero>().SingleAsync(x => x.Id == id)).ProximaEjecucion.Should().Be(fecha.AddMonths(2).UtcDateTime);
        (await db.Set<MovimientoFinanciero>().CountAsync(x => x.MovimientoOrigenId == id)).Should().Be(1);
        (await db.Set<Cuenta>().SingleAsync(c => c.Id == cuentaId)).Saldo.Should().Be(60);
        var enero = await Leer(await http.GetAsync($"caja/resumen?cuentaId={cuentaId}&desde=2024-01-31&hasta=2024-01-31"));
        enero["saldoInicial"]!.GetValue<decimal>().Should().Be(100);
        enero["saldoFinal"]!.GetValue<decimal>().Should().Be(80);
        enero["flujoDiario"]![0]!["fecha"]!.ToString().Should().Be("2024-01-31");
    }

    [Fact]
    public async Task RevertirAbono_ReabreDeudaYSoloDevuelveElImportePagado()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        await using var db = api.Base();
        var pago = await db.Set<PagoProveedor>().FirstAsync();
        var m = await db.Set<MovimientoFinanciero>().SingleAsync(x => x.PagoProveedorId == pago.Id);
        var cuenta = await db.Set<Cuenta>().SingleAsync(x => x.Id == pago.CuentaId);
        var deuda = await db.Set<CuentaPorPagar>().SingleAsync(x => x.Id == pago.CuentaPorPagarId);
        await Leer(await http.PostAsync($"caja/movimientos/{m.Id}/anular", null));
        (await db.Set<Cuenta>().AsNoTracking().SingleAsync(x => x.Id == cuenta.Id)).Saldo.Should().Be(cuenta.Saldo + pago.Monto);
        var nueva = await db.Set<CuentaPorPagar>().AsNoTracking().SingleAsync(x => x.Id == deuda.Id);
        nueva.SaldoPendiente.Should().Be(deuda.SaldoPendiente + pago.Monto);
        nueva.PagadaEn.Should().BeNull();
        var compra = await db.Set<MovimientoFinanciero>().FirstAsync(x => x.CompraId != null);
        (await http.PostAsync($"caja/movimientos/{compra.Id}/anular", null)).StatusCode.Should().Be(HttpStatusCode.Conflict);
    }
}
