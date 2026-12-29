using FluentAssertions;
using Gestion360.Application;
using Gestion360.Domain;
using Gestion360.Infrastructure.Persistencia;
using Gestion360.Infrastructure.Seed;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.SqlServer.TransactSql.ScriptDom;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Gestion360.Tests;

public sealed class PersistenciaTests : IAsyncLifetime
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:;Foreign Keys=True");
    private DbContextOptions<GestionDbContext> Options =>
        new DbContextOptionsBuilder<GestionDbContext>().UseSqlite(_connection).Options;

    private GestionDbContext Abrir(Guid? userId) => new(Options, new UsuarioActual(userId), TimeProvider.System);

    public async Task InitializeAsync()
    {
        await _connection.OpenAsync();
        await using var db = Abrir(null);
        await db.Database.EnsureCreatedAsync();
    }

    public Task DisposeAsync() => _connection.DisposeAsync().AsTask();

    [Fact]
    public void MigracionSqlServer_CubreElModeloYGeneraSqlRepetible()
    {
        using var db = new FabricaDiseno().CreateDbContext([]);
        db.Database.HasPendingModelChanges().Should().BeFalse();
        var sql = db.GetService<IMigrator>().GenerateScript(options: MigrationsSqlGenerationOptions.Idempotent);
        sql.Should().Contain("IF NOT EXISTS").And.Contain("rowversion");
        var parser = new TSql160Parser(initialQuotedIdentifiers: true);
        parser.Parse(new StringReader(sql), out var errores);
        errores.Select(e => $"Línea {e.Line}: {e.Message}").Should().BeEmpty();
        var entidades = typeof(Entidad).Assembly.GetTypes().Where(t => !t.IsAbstract && t.IsSubclassOf(typeof(Entidad)));
        foreach (var tipo in entidades)
        {
            sql.Should().Contain($"CREATE TABLE [{tipo.Name}]");
            var metadata = db.Model.FindEntityType(tipo)!;
            metadata.FindProperty(nameof(Entidad.RowVersion))!.IsConcurrencyToken.Should().BeTrue();
            foreach (var fk in metadata.GetForeignKeys().Where(f => f.PrincipalEntityType.ClrType != typeof(Usuario)))
                fk.PrincipalKey.Properties.Select(p => p.Name).Should().Contain("UserId");
        }
    }

    [Fact]
    public async Task Demo_NoDuplicaDatosYConciliaInventarioYCuentas()
    {
        (await DatosDemo.CargarAsync(Options, TimeProvider.System)).Should().BeTrue();
        (await DatosDemo.CargarAsync(Options, TimeProvider.System)).Should().BeFalse();
        await using var db = Abrir(DatosDemo.AdministradorId);
        var usuario = await db.Set<Usuario>().SingleAsync();
        new PasswordHasher<Usuario>().VerifyHashedPassword(usuario, usuario.PasswordHash, "Demo2026!")
            .Should().Be(PasswordVerificationResult.Success);
        (await db.Set<Categoria>().CountAsync()).Should().Be(8);
        (await db.Set<Cliente>().CountAsync()).Should().Be(12);
        (await db.Set<Proveedor>().CountAsync()).Should().Be(6);
        (await db.Set<Receta>().CountAsync()).Should().Be(4);
        (await db.Set<Pedido>().CountAsync()).Should().Be(12);
        (await db.Set<Presupuesto>().CountAsync()).Should().Be(42);
        (await db.Set<GastoHormiga>().CountAsync()).Should().Be(18);
        (await db.Set<IngresoPersonal>().CountAsync()).Should().Be(6);
        (await db.Set<GastoPersonal>().CountAsync()).Should().Be(42);
        var movimientos = await db.Set<MovimientoInventario>().ToListAsync();
        var productos = await db.Set<Producto>().ToListAsync();
        productos.Should().HaveCount(15);
        foreach (var producto in productos)
        {
            var delta = movimientos.Where(m => m.ProductoId == producto.Id).Sum(m => m.Cantidad);
            (producto.StockInicial + delta).Should().Be(producto.Stock);
        }
        foreach (var material in await db.Set<MateriaPrima>().ToListAsync())
        {
            var delta = movimientos.Where(m => m.MateriaPrimaId == material.Id).Sum(m => m.Cantidad);
            (material.StockInicial + delta).Should().Be(material.Stock);
        }
        var caja = await db.Set<MovimientoFinanciero>().ToListAsync();
        var cuentas = await db.Set<Cuenta>().ToListAsync();
        cuentas.Should().HaveCount(6);
        foreach (var cuenta in cuentas)
        {
            var delta = caja.Where(m => m.CuentaId == cuenta.Id).Sum(m =>
                m.Tipo == TipoMovimiento.Ingreso ? m.Monto : -m.Monto);
            cuenta.Saldo.Should().Be(cuenta.SaldoInicial + delta);
        }
        var ventas = await db.Set<Venta>().ToListAsync();
        ventas.Should().HaveCount(50);
        var cobros = await db.Set<Cobro>().ToListAsync();
        foreach (var venta in ventas)
        {
            venta.Fecha.Kind.Should().Be(DateTimeKind.Utc);
            venta.Total.Should().Be(venta.BaseImponible + venta.Igv).And.Be(venta.Subtotal - venta.Descuento);
            venta.SaldoPendiente.Should().Be(venta.Total - cobros.Where(c => c.VentaId == venta.Id).Sum(c => c.Monto));
        }
        var pagos = await db.Set<PagoProveedor>().ToListAsync();
        foreach (var deuda in await db.Set<CuentaPorPagar>().ToListAsync())
            deuda.SaldoPendiente.Should().Be(deuda.Total - pagos.Where(p => p.CuentaPorPagarId == deuda.Id).Sum(p => p.Monto));
    }

    private async Task<Guid> CrearUsuario(Guid id)
    {
        await using var db = Abrir(id);
        db.Add(new Usuario { Id = id, Nombre = "Administrador", Correo = $"{id}@example.com", PasswordHash = "prueba" });
        var categoria = new Categoria { Nombre = "Periféricos" };
        db.Add(categoria);
        await db.SaveChangesAsync();
        return categoria.Id;
    }

    [Fact]
    public async Task Aislamiento_BloqueaLecturasEscriturasYReferenciasCruzadas()
    {
        var propietario = Guid.NewGuid();
        var otraCategoria = await CrearUsuario(propietario);
        var otro = Guid.NewGuid();
        await CrearUsuario(otro);
        await using var anonimo = Abrir(null);
        (await anonimo.Set<Categoria>().AnyAsync()).Should().BeFalse();
        await using var db = Abrir(otro);
        (await db.Set<Usuario>().SingleAsync()).Id.Should().Be(otro);
        (await db.Set<Categoria>().SingleAsync()).UserId.Should().Be(otro);
        await using var ajeno = Abrir(propietario);
        db.Update(await ajeno.Set<Categoria>().AsNoTracking().SingleAsync());
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => db.SaveChangesAsync());
        db.ChangeTracker.Clear();
        db.Add(new Producto { Nombre = "Mouse", Sku = "M", Precio = 30, CategoriaId = otraCategoria });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task Archivado_ConservaAuditoriaYRechazaVersionObsoleta()
    {
        var id = Guid.NewGuid();
        await CrearUsuario(id);
        await using var uno = Abrir(id);
        await using var dos = Abrir(id);
        var entidad = await uno.Set<Categoria>().SingleAsync();
        var anterior = await dos.Set<Categoria>().SingleAsync();
        entidad.CreatedBy.Should().Be(id);
        entidad.RowVersion.Should().NotBeEmpty();
        uno.Remove(entidad);
        await uno.SaveChangesAsync();
        anterior.Nombre = "Otra";
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => dos.SaveChangesAsync());
        uno.ChangeTracker.Clear();
        (await uno.Set<Categoria>().AnyAsync()).Should().BeFalse();
        var guardada = await uno.Set<Categoria>().IgnoreQueryFilters(["ArchivoLogico"]).SingleAsync();
        guardada.Estado.Should().Be(EstadoRegistro.Archivado);
        guardada.UpdatedBy.Should().Be(id);
        guardada.CreatedAt.Should().Be(anterior.CreatedAt);
        guardada.RowVersion.Should().NotEqual(anterior.RowVersion);
    }

    [Fact]
    public async Task Sku_DebeSerUnicoSoloDentroDelMismoNegocio()
    {
        static Producto CrearProducto(Guid categoriaId) => new()
        {
            Sku = "PRO-X",
            Nombre = "Mouse",
            CategoriaId = categoriaId,
            Costo = 50,
            Precio = 100
        };
        foreach (var id in new[] { Guid.NewGuid(), Guid.NewGuid() })
        {
            var categoria = await CrearUsuario(id);
            await using var db = Abrir(id);
            db.Add(CrearProducto(categoria));
            await db.SaveChangesAsync();
            db.Add(CrearProducto(categoria));
            var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            error.InnerException!.Message.Should().Contain("Producto.Sku");
        }
    }

    [Fact]
    public async Task Cuenta_ImpideArchivadoConSaldoYUsoEnOtroEspacio()
    {
        var id = Guid.NewGuid();
        await CrearUsuario(id);
        await using var db = Abrir(id);
        var cuenta = db.Add(new Cuenta { Nombre = "Caja", SaldoInicial = 120, Espacio = Espacio.Negocio }).Entity;
        await db.SaveChangesAsync();
        db.Remove(cuenta);
        var archivo = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        archivo.InnerException!.Message.Should().Contain("CK_Cuenta_Archivo");
        db.ChangeTracker.Clear();
        db.Add(new IngresoPersonal
        {
            CuentaId = cuenta.Id,
            Nombre = "Sueldo",
            Monto = 100,
            Fecha = DateTime.UtcNow,
            Frecuencia = Frecuencia.Mensual
        });
        var ingreso = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        ingreso.InnerException!.Message.Should().Contain("FOREIGN KEY");
    }
}
