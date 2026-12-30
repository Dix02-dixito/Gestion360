using Gestion360.Domain;
using Microsoft.EntityFrameworkCore;

namespace Gestion360.Infrastructure.Persistencia;

internal static partial class Modelo
{
    private static void VincularCuenta<T>(this ModelBuilder m, Espacio? espacio = null) where T : RegistroUsuario
    {
        m.Entity<T>().HasOne<Cuenta>().WithMany()
            .HasForeignKey(nameof(RegistroUsuario.UserId), nameof(Cuenta.Espacio), "CuentaId")
            .HasPrincipalKey(x => new { x.UserId, x.Espacio, x.Id })
            .OnDelete(DeleteBehavior.NoAction);
        if (espacio.HasValue)
            m.Regla<T>("Espacio", $"[Espacio] = '{espacio}'");
    }

    public static void ConfigurarCompras(this ModelBuilder m)
    {
        m.Entity<Proveedor>().Property(x => x.Ruc).HasMaxLength(11);
        m.Entity<Proveedor>().HasIndex(x => new { x.UserId, x.Ruc }).IsUnique().HasFilter("[Ruc] IS NOT NULL");
        m.Entity<Proveedor>().HasIndex(x => new { x.UserId, x.RazonSocial });
        m.Vincular<Compra, Proveedor>(nameof(Compra.ProveedorId));
        m.Vincular<Compra, Archivo>(nameof(Compra.AdjuntoId));
        m.VincularCuenta<Compra>(Espacio.Negocio);
        m.Entity<Compra>().HasIndex(x => new { x.UserId, x.ProveedorId, x.Comprobante }).IsUnique();
        m.Regla<Compra>("Pago", """
            [Total] > 0 AND (([Condicion] = 'Contado' AND [CuentaId] IS NOT NULL)
            OR ([Condicion] <> 'Contado' AND [CuentaId] IS NULL))
            """);
        m.Vincular<CompraDetalle, Compra>(nameof(CompraDetalle.CompraId));
        m.Vincular<CompraDetalle, Producto>(nameof(CompraDetalle.ProductoId));
        m.Vincular<CompraDetalle, MateriaPrima>(nameof(CompraDetalle.MateriaPrimaId));
        m.Regla<CompraDetalle>("Articulo", UnArticulo);
        m.Regla<CompraDetalle>("Tipo", "([Tipo] = 'Producto' AND [ProductoId] IS NOT NULL) OR ([Tipo] = 'MateriaPrima' AND [MateriaPrimaId] IS NOT NULL)");
        m.Regla<CompraDetalle>("Valores", "[Cantidad] > 0 AND [CostoUnitario] > 0 AND [Total] > 0");
        m.Vincular<CuentaPorPagar, Compra>(nameof(CuentaPorPagar.CompraId));
        m.Entity<CuentaPorPagar>().HasIndex(x => new { x.UserId, x.CompraId }).IsUnique();
        m.Regla<CuentaPorPagar>("Saldo", "[Total] > 0 AND [SaldoPendiente] BETWEEN 0 AND [Total]");
        m.Vincular<PagoProveedor, CuentaPorPagar>(nameof(PagoProveedor.CuentaPorPagarId));
        m.VincularCuenta<PagoProveedor>(Espacio.Negocio);
        m.Regla<PagoProveedor>("Monto", "[Monto] > 0");
        m.Vincular<Receta, Producto>(nameof(Receta.ProductoId));
        m.Regla<Receta>("Costeo", "[Rendimiento] > 0 AND [ManoObra] >= 0 AND [CostosIndirectos] >= 0");
        m.Vincular<RecetaInsumo, Receta>(nameof(RecetaInsumo.RecetaId));
        m.Vincular<RecetaInsumo, MateriaPrima>(nameof(RecetaInsumo.MateriaPrimaId));
        m.Entity<RecetaInsumo>().HasIndex(x => new { x.UserId, x.RecetaId, x.MateriaPrimaId }).IsUnique();
        m.Regla<RecetaInsumo>("Cantidad", "[Cantidad] > 0");
        m.Vincular<LoteProduccion, Receta>(nameof(LoteProduccion.RecetaId));
        m.Vincular<LoteProduccion, Producto>(nameof(LoteProduccion.ProductoId));
        m.Entity<LoteProduccion>().HasIndex(x => new { x.UserId, x.Situacion, x.Fecha });
        m.Entity<Compra>().HasIndex(x => new { x.UserId, x.Situacion, x.Fecha });
        m.Regla<LoteProduccion>("Unidades", """
            [NumeroLotes] > 0 AND [UnidadesPlanificadas] > 0 AND [UnidadesObtenidas] >= 0
            AND [Desperdicio] >= 0 AND [CostoTotal] >= 0
            """);
    }

    public static void ConfigurarFinanzas(this ModelBuilder m)
    {
        m.Regla<Cuenta>("Saldo", "[Saldo] >= 0 AND [SaldoInicial] >= 0");
        m.Regla<Cuenta>("Archivo", "[Estado] <> 'Archivado' OR [Saldo] = 0");
        m.Vincular<Transferencia, Cuenta>(nameof(Transferencia.CuentaOrigenId));
        m.Vincular<Transferencia, Cuenta>(nameof(Transferencia.CuentaDestinoId));
        m.Regla<Transferencia>("Importe", "[Monto] > 0 AND [CuentaOrigenId] <> [CuentaDestinoId]");
        m.VincularCuenta<CierreCaja>(Espacio.Negocio);
        m.Regla<CierreCaja>("Contado", "[Contado] >= 0");
        m.Entity<CierreCaja>().HasIndex(x => new { x.UserId, x.CuentaId, x.Fecha });
        m.Entity<CategoriaFinanciera>().HasIndex(x => new { x.UserId, x.Tipo, x.Nombre }).IsUnique();
        m.Entity<Cuenta>().HasIndex(x => new { x.UserId, x.Espacio, x.Estado });
        m.Entity<MovimientoFinanciero>().HasIndex(x => new { x.UserId, x.TransferenciaId, x.Tipo })
            .IsUnique().HasFilter("[TransferenciaId] IS NOT NULL");
        m.Entity<MovimientoFinanciero>().HasIndex(x => new { x.UserId, x.MovimientoOrigenId, x.Origen })
            .IsUnique().HasFilter("[Origen] = 'Anulacion' AND [MovimientoOrigenId] IS NOT NULL");
        m.Entity<MovimientoFinanciero>().HasIndex(x => new { x.UserId, x.MovimientoOrigenId, x.Fecha })
            .IsUnique().HasFilter("[Origen] = 'Recurrente' AND [MovimientoOrigenId] IS NOT NULL");
        m.VincularCuenta<MovimientoFinanciero>();
        m.Vincular<MovimientoFinanciero, CategoriaFinanciera>(nameof(MovimientoFinanciero.CategoriaFinancieraId));
        m.Vincular<MovimientoFinanciero, CategoriaPersonal>(nameof(MovimientoFinanciero.CategoriaPersonalId));
        m.Vincular<MovimientoFinanciero, Archivo>(nameof(MovimientoFinanciero.ComprobanteId));
        m.Vincular<MovimientoFinanciero, Cobro>(nameof(MovimientoFinanciero.CobroId));
        m.Vincular<MovimientoFinanciero, Compra>(nameof(MovimientoFinanciero.CompraId));
        m.Vincular<MovimientoFinanciero, PagoProveedor>(nameof(MovimientoFinanciero.PagoProveedorId));
        m.Vincular<MovimientoFinanciero, Devolucion>(nameof(MovimientoFinanciero.DevolucionId));
        m.Vincular<MovimientoFinanciero, Transferencia>(nameof(MovimientoFinanciero.TransferenciaId));
        m.Vincular<MovimientoFinanciero, IngresoPersonal>(nameof(MovimientoFinanciero.IngresoPersonalId));
        m.Vincular<MovimientoFinanciero, GastoPersonal>(nameof(MovimientoFinanciero.GastoPersonalId));
        m.Vincular<MovimientoFinanciero, MovimientoFinanciero>(nameof(MovimientoFinanciero.MovimientoOrigenId));
        m.Entity<MovimientoFinanciero>().HasIndex(x => new { x.UserId, x.Espacio, x.Fecha });
        m.Entity<MovimientoFinanciero>().HasIndex(x => new { x.UserId, x.CuentaId, x.Fecha });
        m.Regla<MovimientoFinanciero>("Monto", "[Monto] > 0 AND [SaldoResultante] >= 0");
        m.Regla<MovimientoFinanciero>("Origen", """
            ([Espacio] = 'Negocio' AND [CategoriaPersonalId] IS NULL AND [IngresoPersonalId] IS NULL AND [GastoPersonalId] IS NULL)
            OR ([Espacio] = 'Personal' AND [CategoriaFinancieraId] IS NULL AND [CobroId] IS NULL
                AND [CompraId] IS NULL AND [PagoProveedorId] IS NULL AND [DevolucionId] IS NULL)
            """);
    }

    public static void ConfigurarPersonal(this ModelBuilder m)
    {
        m.Entity<CategoriaPersonal>().HasIndex(x => new { x.UserId, x.Tipo, x.Nombre }).IsUnique();
        m.Vincular<IngresoPersonal, IngresoPersonal>(nameof(IngresoPersonal.OrigenId));
        m.Vincular<GastoPersonal, GastoPersonal>(nameof(GastoPersonal.OrigenId));
        m.Entity<IngresoPersonal>().HasIndex(x => new { x.UserId, x.OrigenId, x.Fecha })
            .IsUnique().HasFilter("[OrigenId] IS NOT NULL");
        m.Entity<GastoPersonal>().HasIndex(x => new { x.UserId, x.OrigenId, x.Fecha })
            .IsUnique().HasFilter("[OrigenId] IS NOT NULL");
        m.Entity<MovimientoFinanciero>().HasIndex(x => new { x.UserId, x.IngresoPersonalId })
            .IsUnique().HasFilter("[IngresoPersonalId] IS NOT NULL AND [AnuladoEn] IS NULL");
        m.Entity<MovimientoFinanciero>().HasIndex(x => new { x.UserId, x.GastoPersonalId })
            .IsUnique().HasFilter("[GastoPersonalId] IS NOT NULL AND [AnuladoEn] IS NULL");
        m.Entity<GastoPersonal>().HasIndex(x => new { x.UserId, x.CategoriaPersonalId, x.Fecha });
        m.Entity<IngresoPersonal>().HasIndex(x => new { x.UserId, x.CuentaId, x.Fecha });
        m.VincularCuenta<IngresoPersonal>(Espacio.Personal);
        m.VincularCuenta<GastoPersonal>(Espacio.Personal);
        m.Vincular<IngresoPersonal, CategoriaPersonal>(nameof(IngresoPersonal.CategoriaPersonalId));
        m.Vincular<GastoPersonal, CategoriaPersonal>(nameof(GastoPersonal.CategoriaPersonalId));
        m.Vincular<Presupuesto, CategoriaPersonal>(nameof(Presupuesto.CategoriaPersonalId));
        m.Vincular<GastoHormiga, CategoriaPersonal>(nameof(GastoHormiga.CategoriaPersonalId));
        m.Entity<Presupuesto>().HasIndex(x => new { x.UserId, x.Anio, x.Mes, x.CategoriaPersonalId }).IsUnique();
        m.Entity<GastoHormiga>().HasIndex(x => new { x.UserId, x.Anio, x.Mes });
        const string periodo = "[Mes] BETWEEN 1 AND 12 AND [Anio] BETWEEN 1 AND 9999";
        m.Regla<IngresoPersonal>("Cobro", "[Monto] > 0 AND ([DiaCobro] IS NULL OR [DiaCobro] BETWEEN 1 AND 31)");
        m.Regla<GastoPersonal>("Pago", "[Monto] > 0 AND ([DiaPago] IS NULL OR [DiaPago] BETWEEN 1 AND 31)");
        m.Regla<Presupuesto>("Periodo", periodo + " AND [Monto] >= 0");
        m.Regla<GastoHormiga>("Periodo", periodo + " AND [CostoUnitario] > 0 AND [VecesAlMes] > 0");
        m.Regla<MetaAhorro>("Objetivo", "[Monto] > 0 AND [HorizonteMeses] > 0 AND [AhorroMensualObjetivo] >= 0");
    }
}
