using FluentValidation;
using Gestion360.Domain;
using MapsterMapper;
using MediatR;

namespace Gestion360.Application.Configuracion;

public sealed record NegocioDto(Guid Id, string Nombre, string? Ruc, string? Rubro, string? Telefono, string? Direccion,
    string? Correo, string Moneda, int StockMinimoPorDefecto, bool PreciosConIgv, bool Alertas, bool VentasAlCredito,
    Guid? LogoId, int PasoCompletado, byte[] RowVersion);
public sealed record SetupDto(int PasoCompletado, int? SiguientePaso, bool Completo, byte[]? RowVersion);
public sealed record VerNegocio : IRequest<NegocioDto>;
public sealed record VerAvance : IRequest<SetupDto>;
public sealed record GuardarNegocio(string Nombre, string? Ruc, string? Rubro, string? Telefono, string? Direccion,
    string? Correo, string? Moneda, int? StockMinimoPorDefecto, bool? PreciosConIgv, bool? Alertas,
    bool? VentasAlCredito, int? PasoCompletado, byte[]? RowVersion) : IRequest<NegocioDto>;

public sealed class NegocioValidador : AbstractValidator<GuardarNegocio>
{
    public NegocioValidador()
    {
        RuleFor(x => x.Nombre).NotEmpty().MaximumLength(240);
        RuleFor(x => x.Ruc).Matches("^[0-9]{11}$").WithMessage("El RUC debe contener 11 dígitos.");
        RuleFor(x => x.Rubro).MaximumLength(240);
        RuleFor(x => x.Direccion).MaximumLength(240);
        RuleFor(x => x.Telefono).MaximumLength(30);
        RuleFor(x => x.Correo).MaximumLength(240).EmailAddress();
        RuleFor(x => x.Moneda).Must(m => m is null or "PEN").WithMessage("La moneda admitida es PEN.");
        RuleFor(x => x.StockMinimoPorDefecto).GreaterThanOrEqualTo(0);
        RuleFor(x => x.PasoCompletado).InclusiveBetween(1, 3);
    }
}

public sealed class Negocios(IDatos db, IMapper mapper) : IRequestHandler<VerNegocio, NegocioDto>,
    IRequestHandler<VerAvance, SetupDto>, IRequestHandler<GuardarNegocio, NegocioDto>
{
    public async Task<NegocioDto> Handle(VerNegocio request, CancellationToken ct) =>
        mapper.Map<NegocioDto>(await db.Exigir(db.Consultar<Negocio>(), ct));

    public async Task<SetupDto> Handle(VerAvance request, CancellationToken ct)
    {
        var negocio = await db.Primero(db.Consultar<Negocio>(), ct);
        var paso = negocio?.PasoCompletado ?? 0;
        return new SetupDto(paso, paso == 3 ? null : paso + 1, paso == 3, negocio?.RowVersion);
    }

    public async Task<NegocioDto> Handle(GuardarNegocio request, CancellationToken ct)
    {
        var negocio = await db.Primero(db.Consultar<Negocio>(), ct);
        if (negocio == null)
        {
            negocio = new Negocio { Nombre = request.Nombre.Trim() };
            db.Agregar(negocio);
        }
        else negocio.VerificarVersion(request.RowVersion);

        var paso = request.PasoCompletado ?? Math.Max(1, negocio.PasoCompletado);
        if (paso > negocio.PasoCompletado + 1)
            throw ErrorApi.CampoInvalido("pasoCompletado", "Completa primero el paso anterior.");
        negocio.Nombre = request.Nombre.Trim();
        negocio.PasoCompletado = Math.Max(paso, negocio.PasoCompletado);
        negocio.Ruc = request.Ruc ?? negocio.Ruc;
        if (negocio.PasoCompletado == 3 && negocio.Ruc == null)
            throw ErrorApi.CampoInvalido("ruc", "El RUC es obligatorio para finalizar la configuración.");
        negocio.Rubro = request.Rubro?.Trim() ?? negocio.Rubro;
        negocio.Telefono = request.Telefono?.Trim() ?? negocio.Telefono;
        negocio.Direccion = request.Direccion?.Trim() ?? negocio.Direccion;
        negocio.Correo = request.Correo?.Trim() ?? negocio.Correo;
        negocio.StockMinimoPorDefecto = request.StockMinimoPorDefecto ?? negocio.StockMinimoPorDefecto;
        negocio.PreciosConIgv = request.PreciosConIgv ?? negocio.PreciosConIgv;
        negocio.Alertas = request.Alertas ?? negocio.Alertas;
        negocio.VentasAlCredito = request.VentasAlCredito ?? negocio.VentasAlCredito;
        await db.Guardar(ct);
        return mapper.Map<NegocioDto>(negocio);
    }
}
