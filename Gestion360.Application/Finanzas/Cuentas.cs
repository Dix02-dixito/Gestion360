using FluentValidation;
using Gestion360.Application.Comercio;
using Gestion360.Application.Configuracion;
using Gestion360.Domain;
using MediatR;
using static Gestion360.Application.Comercio.Reglas;

namespace Gestion360.Application.Finanzas;

public sealed record ListarCuentas : FiltrosPagina, IRequest<Pagina<CuentaDto>>
{
    public Espacio? Espacio { get; init; }
    public TipoCuenta? Tipo { get; init; }
    public EstadoRegistro? Estado { get; init; }
}
public sealed record DatosCuenta(string Nombre, Espacio? Espacio, TipoCuenta? Tipo, string? Banco = null,
    string? Referencia = null, decimal? SaldoInicial = null, EstadoRegistro Estado = EstadoRegistro.Activo, byte[]? RowVersion = null);
public sealed record CuentaDto(Guid Id, string Nombre, Espacio Espacio, TipoCuenta Tipo, string? Banco, string? Referencia,
    decimal SaldoInicial, decimal Saldo, EstadoRegistro Estado, byte[] RowVersion);
public sealed record PatrimonioDto(decimal PatrimonioTotal, decimal Negocio, decimal Personal, int NumeroCuentas);
public sealed record GuardarCuenta(Guid? Id, DatosCuenta Datos) : IRequest<CuentaDto>, ITransaccional;
public sealed record VerCuenta(Guid Id) : IRequest<CuentaDto>;
public sealed record ResumenCuentas : IRequest<PatrimonioDto>;

public sealed class ValidadorCuenta : AbstractValidator<GuardarCuenta>
{
    public ValidadorCuenta()
    {
        RuleFor(x => x.Datos.Nombre).NotEmpty().MaximumLength(240).OverridePropertyName("nombre");
        RuleFor(x => x.Datos.Espacio).NotNull().OverridePropertyName("espacio");
        RuleFor(x => x.Datos.Tipo).NotNull().OverridePropertyName("tipo");
        RuleFor(x => x.Datos.Banco).MaximumLength(240).OverridePropertyName("banco");
        RuleFor(x => x.Datos.Referencia).MaximumLength(240).OverridePropertyName("referencia");
        RuleFor(x => x.Datos.Estado).NotEqual(EstadoRegistro.Archivado)
            .WithMessage("Usa la operación de archivado.").OverridePropertyName("estado");
    }
}

public sealed class Cuentas(IDatos db) : IRequestHandler<ListarCuentas, Pagina<CuentaDto>>,
    IRequestHandler<GuardarCuenta, CuentaDto>, IRequestHandler<VerCuenta, CuentaDto>, IRequestHandler<ResumenCuentas, PatrimonioDto>
{
    private static CuentaDto Ver(Cuenta c) => new(c.Id, c.Nombre, c.Espacio, c.Tipo, c.Banco, c.Referencia,
        c.SaldoInicial, c.Saldo, c.Estado, c.RowVersion);

    public async Task<Pagina<CuentaDto>> Handle(ListarCuentas f, CancellationToken ct)
    {
        f.Validar("nombre", "tipo", "espacio", "banco", "saldo", "createdAt");
        var q = db.Leer<Cuenta>(f.Estado == EstadoRegistro.Archivado);
        if (f.Espacio.HasValue) q = q.Where(x => x.Espacio == f.Espacio);
        if (f.Estado.HasValue) q = q.Where(x => x.Estado == f.Estado);
        if (f.Tipo.HasValue) q = q.Where(x => x.Tipo == f.Tipo);
        if (f.Texto.Length > 0) q = q.Where(x => x.Nombre.Contains(f.Texto) ||
            x.Banco != null && x.Banco.Contains(f.Texto) || x.Referencia != null && x.Referencia.Contains(f.Texto));
        var orden = f.SortBy switch
        {
            "tipo" => f.Orden(q, c => c.Tipo),
            "espacio" => f.Orden(q, c => c.Espacio),
            "banco" => f.Orden(q, c => c.Banco),
            "saldo" => f.Orden(q, c => (double)c.Saldo),
            "createdAt" => f.Orden(q, c => c.CreatedAt, true),
            _ => f.Orden(q, c => c.Nombre)
        };
        var items = await db.Listar(f.Corte(orden), ct);
        return f.Resultado(items.Select(Ver).ToList(), await db.Contar(q, ct));
    }

    public async Task<CuentaDto> Handle(VerCuenta r, CancellationToken ct) =>
        Ver(await db.Exigir(db.Leer<Cuenta>().Where(x => x.Id == r.Id), ct));

    public async Task<PatrimonioDto> Handle(ResumenCuentas r, CancellationToken ct)
    {
        var saldos = await db.Listar(db.Leer<Cuenta>().GroupBy(c => c.Espacio)
            .Select(g => new { Espacio = g.Key, Cantidad = g.Count(), Saldo = g.Sum(c => c.Saldo) }), ct);
        return new(saldos.Sum(x => x.Saldo), saldos.Where(x => x.Espacio == Espacio.Negocio).Sum(x => x.Saldo),
            saldos.Where(x => x.Espacio == Espacio.Personal).Sum(x => x.Saldo), saldos.Sum(x => x.Cantidad));
    }

    public async Task<CuentaDto> Handle(GuardarCuenta r, CancellationToken ct)
    {
        var d = r.Datos;
        Importe(d.SaldoInicial ?? 0, "saldoInicial", true);
        Cuenta cuenta;
        if (r.Id.HasValue)
        {
            cuenta = await db.Exigir(db.Consultar<Cuenta>().Where(x => x.Id == r.Id), ct);
            cuenta.VerificarVersion(d.RowVersion);
            Exigir(d.Espacio == cuenta.Espacio, "espacio", "El espacio de una cuenta no se puede cambiar.");
            Exigir(d.SaldoInicial == null || d.SaldoInicial == cuenta.SaldoInicial, "saldoInicial",
                "El saldo de apertura es fijo. Usa un movimiento para corregir el saldo.");
            if (d.Estado == EstadoRegistro.Inactivo) await LibroCaja.ValidarBaja(db, cuenta, ct);
        }
        else
        {
            cuenta = new Cuenta { Nombre = d.Nombre, Espacio = d.Espacio!.Value, SaldoInicial = d.SaldoInicial ?? 0 };
            db.Agregar(cuenta);
        }
        cuenta.Nombre = d.Nombre.Trim();
        cuenta.Tipo = d.Tipo!.Value;
        cuenta.Banco = d.Banco?.Trim();
        cuenta.Referencia = d.Referencia?.Trim();
        cuenta.Estado = d.Estado;
        await db.Guardar(ct);
        return Ver(cuenta);
    }
}
