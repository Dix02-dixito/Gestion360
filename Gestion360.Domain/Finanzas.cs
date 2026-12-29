namespace Gestion360.Domain;

public enum TipoMovimiento { Ingreso, Egreso }
public enum TipoCuenta { CuentaCorriente, Ahorros, Sueldo, BilleteraDigital, Efectivo, TarjetaCredito }
public enum TipoTransferencia { Interna, RetiroPropietario, AportePropietario }
public enum OrigenMovimiento
{
    Manual, Cobro, Compra, PagoProveedor, Devolucion, Transferencia, IngresoPersonal,
    GastoPersonal, Recurrente, Anulacion
}

public sealed class Cuenta : RegistroUsuario
{
    public required string Nombre { get; set; }
    public Espacio Espacio { get; init; }
    public TipoCuenta Tipo { get; set; }
    public string? Banco { get; set; }
    public string? Referencia { get; set; }
    private decimal _saldoInicial;
    public decimal SaldoInicial
    {
        get => _saldoInicial;
        init => Saldo = _saldoInicial = value;
    }
    public decimal Saldo { get; private set; }

    public void AplicarMonto(TipoMovimiento tipo, decimal monto)
    {
        if (monto <= 0 || monto != decimal.Round(monto, 2))
            throw new ArgumentOutOfRangeException(nameof(monto), "Monto inválido.");
        if (tipo == TipoMovimiento.Egreso && Saldo < monto)
            throw new InvalidOperationException("Saldo insuficiente.");
        Saldo += tipo == TipoMovimiento.Ingreso ? monto : -monto;
    }
}

public sealed class Transferencia : RegistroUsuario
{
    public Guid CuentaOrigenId { get; init; }
    public Guid CuentaDestinoId { get; init; }
    public decimal Monto { get; init; }
    public required string Concepto { get; init; }
    public DateTime Fecha { get; init; }
    public TipoTransferencia Tipo { get; init; }
    public DateTime? AnuladaEn { get; set; }

    public static Transferencia Ejecutar(Cuenta origen, Cuenta destino, decimal monto, string concepto, DateTime fecha)
    {
        if (origen.Id == destino.Id || origen.UserId != destino.UserId ||
            origen.Estado != EstadoRegistro.Activo || destino.Estado != EstadoRegistro.Activo)
            throw new InvalidOperationException("Las cuentas no admiten esta transferencia.");
        if (monto <= 0 || monto != decimal.Round(monto, 2) || monto > origen.Saldo ||
            destino.Saldo + monto > 9999999999999999.99m)
            throw new ArgumentOutOfRangeException(nameof(monto));
        origen.AplicarMonto(TipoMovimiento.Egreso, monto);
        destino.AplicarMonto(TipoMovimiento.Ingreso, monto);
        return new Transferencia
        {
            CuentaOrigenId = origen.Id,
            CuentaDestinoId = destino.Id,
            Monto = monto,
            Concepto = concepto,
            Fecha = fecha,
            Tipo = origen.Espacio == destino.Espacio ? TipoTransferencia.Interna :
                origen.Espacio == Espacio.Negocio ? TipoTransferencia.RetiroPropietario : TipoTransferencia.AportePropietario
        };
    }
}

public sealed class CategoriaFinanciera : RegistroUsuario
{
    public required string Nombre { get; set; }
    public TipoMovimiento Tipo { get; set; }
}

public sealed class MovimientoFinanciero : RegistroUsuario
{
    public Guid CuentaId { get; init; }
    public Espacio Espacio { get; init; }
    public TipoMovimiento Tipo { get; init; }
    public OrigenMovimiento Origen { get; init; }
    public Guid? CategoriaFinancieraId { get; init; }
    public Guid? CategoriaPersonalId { get; init; }
    public decimal Monto { get; init; }
    public required string Descripcion { get; init; }
    public DateTime Fecha { get; init; }
    public decimal SaldoResultante { get; init; }
    public Guid? ComprobanteId { get; init; }
    public bool Recurrente { get; set; }
    public DateTime? ProximaEjecucion { get; set; }
    public DateTime? AnuladoEn { get; set; }
    public Guid? MovimientoOrigenId { get; init; }
    public Guid? CobroId { get; init; }
    public Guid? CompraId { get; init; }
    public Guid? PagoProveedorId { get; init; }
    public Guid? DevolucionId { get; init; }
    public Guid? TransferenciaId { get; init; }
    public Guid? IngresoPersonalId { get; init; }
    public Guid? GastoPersonalId { get; init; }
}

public sealed class CierreCaja : RegistroUsuario
{
    public Guid CuentaId { get; init; }
    public Espacio Espacio { get; private set; } = Espacio.Negocio;
    public DateTime Fecha { get; init; }
    public decimal Esperado { get; init; }
    public decimal Contado { get; init; }
    public decimal Diferencia => Contado - Esperado;
    public string? Observacion { get; init; }
}
