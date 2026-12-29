using Gestion360.Domain;
using Microsoft.EntityFrameworkCore;

namespace Gestion360.Infrastructure.Persistencia;

internal static partial class Modelo
{
    // El propietario forma parte de la clave referenciada, incluso en relaciones opcionales.
    private static void Vincular<T, TPrincipal>(this ModelBuilder m, string campo)
        where T : RegistroUsuario where TPrincipal : RegistroUsuario =>
        m.Entity<T>().HasOne<TPrincipal>().WithMany()
            .HasForeignKey(nameof(RegistroUsuario.UserId), campo)
            .HasPrincipalKey(p => new { p.UserId, p.Id })
            .OnDelete(DeleteBehavior.NoAction);

    private static void Regla<T>(this ModelBuilder m, string nombre, string sql) where T : Entidad =>
        m.Entity<T>().ToTable(t => t.HasCheckConstraint($"CK_{typeof(T).Name}_{nombre}", sql));

    public static void ConfigurarAcceso(this ModelBuilder m)
    {
        m.Entity<Usuario>().Property(x => x.Correo).HasMaxLength(254);
        m.Entity<Usuario>().Property(x => x.PasswordHash).HasMaxLength(512);
        m.Entity<RefreshToken>().HasIndex(x => x.TokenHash).IsUnique();
        m.Entity<RefreshToken>().HasIndex(x => new { x.UserId, x.FamiliaId });
        m.Vincular<RefreshToken, RefreshToken>(nameof(RefreshToken.ReemplazadoPorId));
        m.Entity<CodigoRecuperacion>().HasIndex(x => new { x.UserId, x.ExpiraEn });
        m.Entity<Negocio>().HasIndex(x => x.UserId).IsUnique();
        m.Entity<Negocio>().Property(x => x.Ruc).HasMaxLength(11);
        m.Entity<Negocio>().Property(x => x.Moneda).HasMaxLength(3);
        m.Regla<Negocio>("Configuracion", "[StockMinimoPorDefecto] >= 0 AND [PasoCompletado] BETWEEN 0 AND 3 AND [Moneda] = 'PEN'");
        m.Vincular<Negocio, Archivo>(nameof(Negocio.LogoId));
        m.Entity<Preferencias>().HasIndex(x => x.UserId).IsUnique();
        m.Entity<Notificacion>().HasIndex(x => new { x.UserId, x.ClaveAviso }).IsUnique().HasFilter("[ClaveAviso] IS NOT NULL");
        m.Entity<Notificacion>().HasIndex(x => new { x.UserId, x.Espacio, x.LeidaEn, x.CreatedAt });
        m.Entity<Notificacion>().Property(x => x.Detalle).HasMaxLength(1500);
        m.Entity<Archivo>().HasIndex(x => new { x.UserId, x.Clave }).IsUnique();
        m.Entity<Archivo>().Property(x => x.Clave).HasMaxLength(500);
        m.Regla<Archivo>("Tamano", "[Bytes] > 0");
    }

    public static void ConfigurarInventario(this ModelBuilder m)
    {
        m.Entity<Categoria>().HasIndex(x => new { x.UserId, x.Nombre }).IsUnique();
        m.Entity<Producto>().Property(x => x.Sku).HasMaxLength(64);
        m.Entity<Producto>().HasIndex(x => new { x.UserId, x.Sku }).IsUnique();
        m.Entity<Producto>().Property(x => x.Descripcion).HasMaxLength(2000);
        m.Vincular<Producto, Categoria>(nameof(Producto.CategoriaId));
        m.Vincular<Producto, Proveedor>(nameof(Producto.ProveedorId));
        m.Regla<Producto>("Precios", "[Costo] >= 0 AND [Precio] > [Costo]");
        const string stock = "[Stock] >= 0 AND [StockInicial] >= 0 AND [StockMinimo] >= 0";
        m.Regla<Producto>("Stock", stock);
        m.Vincular<ProductoImagen, Producto>(nameof(ProductoImagen.ProductoId));
        m.Vincular<ProductoImagen, Archivo>(nameof(ProductoImagen.OriginalId));
        m.Vincular<ProductoImagen, Archivo>(nameof(ProductoImagen.MedianaId));
        m.Vincular<ProductoImagen, Archivo>(nameof(ProductoImagen.MiniaturaId));
        m.Entity<ProductoImagen>().HasIndex(x => new { x.UserId, x.ProductoId })
            .IsUnique().HasFilter("[Principal] = 1 AND [Estado] = 'Activo'");
        m.Vincular<MateriaPrima, Proveedor>(nameof(MateriaPrima.ProveedorId));
        m.Regla<MateriaPrima>("Stock", stock + " AND [Costo] >= 0");
        m.Vincular<AjusteInventario, Producto>(nameof(AjusteInventario.ProductoId));
        m.Vincular<AjusteInventario, MateriaPrima>(nameof(AjusteInventario.MateriaPrimaId));
        m.Regla<AjusteInventario>("Articulo", UnArticulo);
        m.Regla<AjusteInventario>("Cantidad", "[Cantidad] > 0");
        m.Vincular<MovimientoInventario, Producto>(nameof(MovimientoInventario.ProductoId));
        m.Vincular<MovimientoInventario, MateriaPrima>(nameof(MovimientoInventario.MateriaPrimaId));
        m.Vincular<MovimientoInventario, Venta>(nameof(MovimientoInventario.VentaId));
        m.Vincular<MovimientoInventario, Compra>(nameof(MovimientoInventario.CompraId));
        m.Vincular<MovimientoInventario, AjusteInventario>(nameof(MovimientoInventario.AjusteId));
        m.Vincular<MovimientoInventario, LoteProduccion>(nameof(MovimientoInventario.LoteId));
        m.Vincular<MovimientoInventario, Devolucion>(nameof(MovimientoInventario.DevolucionId));
        m.Entity<MovimientoInventario>().HasIndex(x => new { x.UserId, x.ProductoId, x.Fecha });
        m.Regla<MovimientoInventario>("Articulo", UnArticulo);
        m.Regla<MovimientoInventario>("Valores", "[Cantidad] <> 0 AND [StockResultante] >= 0 AND [CostoUnitario] >= 0");
        m.Regla<MovimientoInventario>("Origen", """
            (CASE WHEN [VentaId] IS NULL THEN 0 ELSE 1 END +
             CASE WHEN [CompraId] IS NULL THEN 0 ELSE 1 END +
             CASE WHEN [LoteId] IS NULL THEN 0 ELSE 1 END +
             CASE WHEN [AjusteId] IS NULL THEN 0 ELSE 1 END +
             CASE WHEN [DevolucionId] IS NULL THEN 0 ELSE 1 END) = 1
            """);
    }

    private const string UnArticulo = """
        ([ProductoId] IS NOT NULL AND [MateriaPrimaId] IS NULL) OR
        ([ProductoId] IS NULL AND [MateriaPrimaId] IS NOT NULL)
        """;

    public static void ConfigurarVentas(this ModelBuilder m)
    {
        m.Vincular<Venta, Cliente>(nameof(Venta.ClienteId));
        m.Vincular<Venta, Pedido>(nameof(Venta.PedidoId));
        m.Entity<Venta>().HasIndex(x => new { x.UserId, x.Numero }).IsUnique();
        m.Entity<Venta>().HasIndex(x => new { x.UserId, x.Situacion, x.Fecha });
        m.Regla<Venta>("Montos", """
            [Subtotal] >= 0 AND [Descuento] BETWEEN 0 AND [Subtotal]
            AND [SaldoPendiente] BETWEEN 0 AND [Total] AND [MontoRecibido] >= 0
            AND [Vuelto] BETWEEN 0 AND [MontoRecibido] AND [Igv] >= 0 AND [BaseImponible] >= 0
            AND ROUND([BaseImponible] + [Igv], 2) = [Total]
            """);
        m.Vincular<VentaDetalle, Venta>(nameof(VentaDetalle.VentaId));
        m.Vincular<VentaDetalle, Producto>(nameof(VentaDetalle.ProductoId));
        m.Regla<VentaDetalle>("Linea", "[Cantidad] > 0 AND [CostoUnitario] >= 0 AND [PrecioUnitario] > 0 AND [Descuento] >= 0 AND [Total] >= 0");
        m.Vincular<Pedido, Cliente>(nameof(Pedido.ClienteId));
        m.Entity<Pedido>().HasIndex(x => new { x.UserId, x.Numero }).IsUnique();
        m.Entity<Pedido>().HasIndex(x => new { x.UserId, x.Situacion, x.FechaEntrega });
        m.Regla<Pedido>("Montos", "[Total] > 0 AND [Anticipo] BETWEEN 0 AND [Total] AND [SaldoPendiente] BETWEEN 0 AND [Total]");
        m.Vincular<PedidoDetalle, Pedido>(nameof(PedidoDetalle.PedidoId));
        m.Vincular<PedidoDetalle, Producto>(nameof(PedidoDetalle.ProductoId));
        m.Regla<PedidoDetalle>("Linea", "[Cantidad] > 0 AND [PrecioUnitario] > 0 AND [Total] > 0");
        m.Vincular<PedidoHistorialEstado, Pedido>(nameof(PedidoHistorialEstado.PedidoId));
        m.Vincular<Cobro, Venta>(nameof(Cobro.VentaId));
        m.Vincular<Cobro, Pedido>(nameof(Cobro.PedidoId));
        m.VincularCuenta<Cobro>(Espacio.Negocio);
        m.Regla<Cobro>("Documento", """
            [Monto] > 0 AND (([VentaId] IS NOT NULL AND [PedidoId] IS NULL AND [EsAnticipo] = 0)
                OR ([VentaId] IS NULL AND [PedidoId] IS NOT NULL))
            """);
        m.Vincular<Devolucion, Pedido>(nameof(Devolucion.PedidoId));
        m.Entity<Devolucion>().HasOne<VentaDetalle>().WithMany()
            .HasForeignKey(x => new { x.UserId, x.VentaId, x.ProductoId })
            .HasPrincipalKey(x => new { x.UserId, x.VentaId, x.ProductoId })
            .OnDelete(DeleteBehavior.NoAction);
        m.Regla<Devolucion>("Credito", "[CreditoAplicado] BETWEEN 0 AND [Monto]");
        m.Regla<Devolucion>("Documento", """
            [Monto] >= 0 AND (
            ([VentaId] IS NOT NULL AND [ProductoId] IS NOT NULL AND [PedidoId] IS NULL AND [Cantidad] > 0)
            OR ([PedidoId] IS NOT NULL AND [VentaId] IS NULL AND [ProductoId] IS NULL AND [Cantidad] = 0 AND [ReingresarStock] = 0))
            """);
    }
}
