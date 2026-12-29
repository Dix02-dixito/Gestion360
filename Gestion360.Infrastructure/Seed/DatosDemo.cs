using System.Data;
using Gestion360.Application;
using Gestion360.Domain;
using Gestion360.Infrastructure.Persistencia;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Gestion360.Infrastructure.Seed;

public static class DatosDemo
{
    public static readonly Guid AdministradorId = Guid.Parse("30cd8d95-4280-400b-9913-5e528515e360");
    public const string Correo = "jesus.rivera@neogear.pe";

    public static async Task<bool> CargarAsync(DbContextOptions<GestionDbContext> options, TimeProvider reloj,
        CancellationToken cancellationToken = default)
    {
        await using var db = new GestionDbContext(options, new UsuarioActual(AdministradorId), reloj);
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        if (await db.Set<Usuario>().IgnoreQueryFilters(["ArchivoLogico"]).AnyAsync(cancellationToken))
            return false;

        var usuario = new Usuario
        {
            Id = AdministradorId,
            Nombre = "Jesús Rivera",
            Telefono = "999000360",
            Correo = Correo,
            PasswordHash = string.Empty
        };
        usuario.PasswordHash = new PasswordHasher<Usuario>().HashPassword(usuario, "Demo2026!");
        db.Add(usuario);
        db.Add(new Negocio
        {
            Nombre = "NeoGear Perú",
            Ruc = "20601234565",
            Rubro = "Periféricos gamer y moda DTF",
            Direccion = "C.C. Compuplaza, Av. Garcilaso de la Vega 1348, Lima",
            Telefono = usuario.Telefono,
            Correo = Correo,
            PasoCompletado = 3,
            VentasAlCredito = true
        });
        db.Add(new Preferencias { EspacioInicial = Espacio.Negocio });

        new EscenarioDemo(db, reloj.GetUtcNow().UtcDateTime).Generar();
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }
}

internal sealed partial class EscenarioDemo(GestionDbContext db, DateTime ahora)
{
    private readonly List<(DateTime Fecha, Action Ejecutar)> _agenda = [];
    private readonly Cuenta[] _cuentas =
    [
        new() { Nombre = "BCP Negocio", Banco = "BCP", Tipo = TipoCuenta.CuentaCorriente, SaldoInicial = 18000 },
        new() { Nombre = "Caja tienda", Tipo = TipoCuenta.Efectivo, SaldoInicial = 1200 },
        new() { Nombre = "Yape Negocio", Banco = "BCP", Tipo = TipoCuenta.BilleteraDigital, SaldoInicial = 850 },
        new() { Nombre = "Interbank Ahorro", Banco = "Interbank", Espacio = Espacio.Personal, Tipo = TipoCuenta.Ahorros, SaldoInicial = 2400 },
        new() { Nombre = "BBVA Sueldo", Banco = "BBVA", Espacio = Espacio.Personal, Tipo = TipoCuenta.Sueldo, SaldoInicial = 1600 },
        new() { Nombre = "Efectivo", Espacio = Espacio.Personal, Tipo = TipoCuenta.Efectivo, SaldoInicial = 400 }
    ];

    private readonly CategoriaFinanciera[] _rubros =
    [
        new() { Nombre = "Ventas y anticipos", Tipo = TipoMovimiento.Ingreso },
        new() { Nombre = "Compras", Tipo = TipoMovimiento.Egreso },
        new() { Nombre = "Alquiler del local", Tipo = TipoMovimiento.Egreso },
        new() { Nombre = "Devoluciones", Tipo = TipoMovimiento.Egreso },
        new() { Nombre = "Publicidad", Tipo = TipoMovimiento.Egreso }
    ];

    private T Agregar<T>(T entidad) where T : Entidad
    {
        db.Add(entidad);
        return entidad;
    }

    public void Generar()
    {
        db.AddRange(_cuentas);
        db.AddRange(_rubros);
        var proveedores = CrearProveedores();
        var productos = CrearProductos(proveedores);
        var clientes = CrearClientes();
        ProgramarProduccion(proveedores, productos);
        ProgramarCompras(productos, proveedores);
        ProgramarVentasYPedidos(productos, clientes);
        ProgramarFinanzas();

        // Los saldos y existencias resultantes deben reflejar el orden real de las operaciones.
        foreach (var evento in _agenda.OrderBy(e => e.Fecha))
            evento.Ejecutar();

        Agregar(new CierreCaja
        {
            Fecha = ahora,
            CuentaId = _cuentas[1].Id,
            Esperado = _cuentas[1].Saldo,
            Contado = _cuentas[1].Saldo
        });
        foreach (var producto in productos.Where(p => p.Stock <= p.StockMinimo))
            Agregar(new Notificacion
            {
                Tipo = producto.Stock == 0 ? TipoNotificacion.Agotado : TipoNotificacion.StockBajo,
                ClaveAviso = $"{TimeZoneInfo.ConvertTimeFromUtc(ahora, TimeZoneInfo.FindSystemTimeZoneById("America/Lima")):yyyyMMdd}/" +
                    $"{(producto.Stock == 0 ? TipoNotificacion.Agotado : TipoNotificacion.StockBajo)}/productos/{producto.Id}",
                Titulo = "Reponer existencias",
                Detalle = $"{producto.Nombre}: {producto.Stock} unidades",
                Espacio = Espacio.Negocio,
                Ruta = $"/negocio/productos/{producto.Id}"
            });
    }

    private void RegistrarCaja(Cuenta cuenta, DateTime fecha, TipoMovimiento tipo, decimal monto,
        string descripcion, Entidad referencia, CategoriaFinanciera? categoria = null, bool recurrente = false)
    {
        cuenta.AplicarMonto(tipo, monto);
        var origen = referencia switch
        {
            Cobro => OrigenMovimiento.Cobro,
            Compra => OrigenMovimiento.Compra,
            PagoProveedor => OrigenMovimiento.PagoProveedor,
            Devolucion => OrigenMovimiento.Devolucion,
            Transferencia => OrigenMovimiento.Transferencia,
            IngresoPersonal => OrigenMovimiento.IngresoPersonal,
            GastoPersonal => OrigenMovimiento.GastoPersonal,
            CategoriaFinanciera => OrigenMovimiento.Manual,
            _ => throw new InvalidOperationException("Origen de caja desconocido.")
        };
        Agregar(new MovimientoFinanciero
        {
            CuentaId = cuenta.Id,
            Espacio = cuenta.Espacio,
            Fecha = fecha,
            Tipo = tipo,
            Origen = origen,
            Monto = monto,
            SaldoResultante = cuenta.Saldo,
            Descripcion = descripcion,
            CobroId = (referencia as Cobro)?.Id,
            CompraId = (referencia as Compra)?.Id,
            PagoProveedorId = (referencia as PagoProveedor)?.Id,
            DevolucionId = (referencia as Devolucion)?.Id,
            TransferenciaId = (referencia as Transferencia)?.Id,
            IngresoPersonalId = (referencia as IngresoPersonal)?.Id,
            GastoPersonalId = (referencia as GastoPersonal)?.Id,
            CategoriaFinancieraId = categoria?.Id ?? (referencia as CategoriaFinanciera)?.Id,
            CategoriaPersonalId = (referencia as GastoPersonal)?.CategoriaPersonalId
                ?? (referencia as IngresoPersonal)?.CategoriaPersonalId,
            Recurrente = recurrente,
            ProximaEjecucion = recurrente ? fecha.AddMonths(1) : null
        });
    }

    private void MoverStock(RegistroUsuario articulo, int cantidad, TipoMovimientoInventario tipo,
        DateTime fecha, RegistroUsuario documento)
    {
        var producto = articulo as Producto;
        var material = articulo as MateriaPrima;
        producto?.AplicarStock(cantidad);
        material?.AplicarStock(cantidad);
        Agregar(new MovimientoInventario
        {
            Fecha = fecha,
            Tipo = tipo,
            ProductoId = producto?.Id,
            MateriaPrimaId = material?.Id,
            Cantidad = cantidad,
            StockResultante = producto?.Stock ?? material!.Stock,
            CostoUnitario = documento is LoteProduccion lote && tipo == TipoMovimientoInventario.EntradaProduccion
                ? CalculoVenta.Redondear(lote.CostoTotal / lote.UnidadesObtenidas)
                : producto?.Costo ?? material!.Costo,
            CompraId = (documento as Compra)?.Id,
            VentaId = (documento as Venta)?.Id,
            LoteId = (documento as LoteProduccion)?.Id,
            DevolucionId = (documento as Devolucion)?.Id,
            AjusteId = (documento as AjusteInventario)?.Id
        });
    }
}
