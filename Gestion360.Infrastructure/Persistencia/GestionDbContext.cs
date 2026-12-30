using Gestion360.Application;
using Gestion360.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Gestion360.Infrastructure.Persistencia;

public sealed class GestionDbContext(DbContextOptions<GestionDbContext> options, UsuarioActual usuario,
    TimeProvider reloj) : DbContext(options)
{
    private Guid? UserId => usuario.UserId;

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        builder.Properties<decimal>().HavePrecision(18, 2);
        builder.Properties<string>().HaveMaxLength(240);
        builder.Properties<Enum>().HaveConversion<string>().HaveMaxLength(32);
        builder.Properties<DateTime>().HaveConversion<FechaUtc>();
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        var admin = model.Entity<Usuario>();
        admin.HasQueryFilter("Usuario", u => u.Id == UserId);
        admin.HasQueryFilter("ArchivoLogico", u => u.Estado != EstadoRegistro.Archivado);
        admin.HasIndex(u => u.Correo).IsUnique();
        admin.HasOne<Archivo>().WithMany()
            .HasForeignKey(u => new { u.Id, u.AvatarId })
            .HasPrincipalKey(a => new { a.UserId, a.Id })
            .OnDelete(DeleteBehavior.NoAction);

        void Registrar<T>() where T : RegistroUsuario
        {
            var b = model.Entity<T>();
            b.HasQueryFilter("Usuario", e => e.UserId == UserId);
            b.HasQueryFilter("ArchivoLogico", e => e.Estado != EstadoRegistro.Archivado);
            b.Property(e => e.UserId).IsConcurrencyToken();
            b.HasOne<Usuario>().WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.NoAction);
            b.HasIndex(e => new { e.UserId, e.Estado });
        }

        Registrar<RefreshToken>();
        Registrar<CodigoRecuperacion>();
        Registrar<Negocio>();
        Registrar<Preferencias>();
        Registrar<Notificacion>();
        Registrar<Archivo>();
        Registrar<Categoria>();
        Registrar<Producto>();
        Registrar<ProductoImagen>();
        Registrar<MovimientoInventario>();
        Registrar<AjusteInventario>();
        Registrar<Cliente>();
        Registrar<Venta>();
        Registrar<VentaDetalle>();
        Registrar<Pedido>();
        Registrar<PedidoDetalle>();
        Registrar<PedidoHistorialEstado>();
        Registrar<Cobro>();
        Registrar<Devolucion>();
        Registrar<Proveedor>();
        Registrar<Compra>();
        Registrar<CompraDetalle>();
        Registrar<CuentaPorPagar>();
        Registrar<PagoProveedor>();
        Registrar<MateriaPrima>();
        Registrar<Receta>();
        Registrar<RecetaInsumo>();
        Registrar<LoteProduccion>();
        Registrar<CategoriaFinanciera>();
        Registrar<MovimientoFinanciero>();
        Registrar<CierreCaja>();
        Registrar<Cuenta>();
        Registrar<Transferencia>();
        Registrar<IngresoPersonal>();
        Registrar<GastoPersonal>();
        Registrar<CategoriaPersonal>();
        Registrar<Presupuesto>();
        Registrar<GastoHormiga>();
        Registrar<Recordatorio>();
        Registrar<MetaAhorro>();

        model.ConfigurarAcceso();
        model.ConfigurarInventario();
        model.ConfigurarVentas();
        model.ConfigurarCompras();
        model.ConfigurarFinanzas();
        model.ConfigurarPersonal();
        if (Database.IsSqlServer())
        {
            const string ruc = "LEN([Ruc]) = 11 AND [Ruc] NOT LIKE '%[^0-9]%'";
            model.Entity<Negocio>().ToTable(t => t.HasCheckConstraint("CK_Negocio_Ruc", $"[Ruc] IS NULL OR ({ruc})"));
            model.Entity<Proveedor>().ToTable(t => t.HasCheckConstraint("CK_Proveedor_Ruc", $"[Ruc] IS NULL OR ({ruc})"));
        }

        foreach (var type in model.Model.GetEntityTypes())
        {
            var b = model.Entity(type.ClrType);
            b.ToTable(type.ClrType.Name);
            b.Property(nameof(Entidad.Id)).ValueGeneratedNever();
            var version = b.Property(nameof(Entidad.RowVersion));
            if (Database.IsSqlServer()) version.IsRowVersion();
            else
            {
                version.IsConcurrencyToken().ValueGeneratedNever();
                // SQLite usa TEXT para decimal y compararía los importes lexicográficamente.
                foreach (var column in type.GetProperties().Where(p => p.ClrType == typeof(decimal) || p.ClrType == typeof(decimal?)))
                    column.SetColumnType("NUMERIC");
            }

            if (type.ClrType == typeof(Usuario)) continue;
            foreach (var prop in new[] { "Nombre", "Fecha", "Vencimiento", "ProximaEjecucion" })
                if (type.FindProperty(prop) != null)
                    b.HasIndex(nameof(RegistroUsuario.UserId), prop);
        }
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        Auditar();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        Auditar();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void Auditar()
    {
        if (UserId is not Guid id || id == Guid.Empty)
            throw new UnauthorizedAccessException("Se requiere un administrador.");

        var ahora = reloj.GetUtcNow().UtcDateTime;
        foreach (var entry in ChangeTracker.Entries<Entidad>().ToList())
        {
            if (entry.State is EntityState.Unchanged or EntityState.Detached) continue;
            var entidad = entry.Entity;
            if (entidad is RegistroUsuario registro)
            {
                if (entry.State == EntityState.Added && registro.UserId == Guid.Empty)
                    registro.UserId = id;
                if (registro.UserId != id || (entry.State != EntityState.Added &&
                    entry.Property(nameof(RegistroUsuario.UserId)).OriginalValue is Guid original && original != id))
                    throw new UnauthorizedAccessException("El registro pertenece a otro administrador.");
            }
            else if (entidad.Id != id)
                throw new UnauthorizedAccessException("El perfil pertenece a otro administrador.");

            if (entry.State == EntityState.Deleted)
            {
                entry.State = EntityState.Unchanged;
                entidad.Estado = EstadoRegistro.Archivado;
            }

            if (entry.State == EntityState.Added)
            {
                entidad.CreatedAt = ahora;
                entidad.CreatedBy = id;
            }
            else
            {
                entry.Property(e => e.CreatedAt).IsModified = false;
                entry.Property(e => e.CreatedBy).IsModified = false;
            }
            entidad.UpdatedAt = ahora;
            entidad.UpdatedBy = id;
            if (!Database.IsSqlServer()) entidad.RowVersion = Guid.NewGuid().ToByteArray();
        }
    }

    private sealed class FechaUtc() : ValueConverter<DateTime, DateTime>(
        value => VerificarUtc(value), value => DateTime.SpecifyKind(value, DateTimeKind.Utc))
    {
        private static DateTime VerificarUtc(DateTime value) => value.Kind == DateTimeKind.Utc
            ? value : throw new InvalidOperationException("La fecha debe estar en UTC.");
    }
}
