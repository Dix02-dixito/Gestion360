using FluentValidation;

namespace Gestion360.Application.Acceso;

public static class ReglasAcceso
{
    public static void ValidarCorreo<T>(this IRuleBuilder<T, string> regla) =>
        regla.NotEmpty().MaximumLength(254).EmailAddress().WithMessage("Ingresa un correo válido.");
    public static void ValidarClave<T>(this IRuleBuilder<T, string> regla) =>
        regla.NotEmpty().Length(8, 128).Must(s => s != null && s.Any(char.IsLetter) && s.Any(char.IsDigit))
            .WithMessage("Usa al menos 8 caracteres con letras y números.");
}

public sealed class LoginValidador : AbstractValidator<Login>
{
    public LoginValidador()
    {
        RuleFor(x => x.Correo).ValidarCorreo();
        RuleFor(x => x.Password).NotEmpty().MaximumLength(128);
    }
}

public sealed class CodigoValidador : AbstractValidator<SolicitarCodigo>
{
    public CodigoValidador() => RuleFor(x => x.Correo).ValidarCorreo();
}

public sealed class VerificarValidador : AbstractValidator<VerificarCodigo>
{
    public VerificarValidador()
    {
        RuleFor(x => x.Correo).ValidarCorreo();
        RuleFor(x => x.Codigo).NotEmpty().Matches("^[0-9]{6}$").WithMessage("Ingresa los seis dígitos del código.");
    }
}

public sealed class RestablecerValidador : AbstractValidator<RestablecerPassword>
{
    public RestablecerValidador()
    {
        RuleFor(x => x.Correo).ValidarCorreo();
        RuleFor(x => x.NuevaPassword).ValidarClave();
        RuleFor(x => x.TokenRestablecimiento).NotEmpty().MaximumLength(128);
    }
}

public sealed class CambiarValidador : AbstractValidator<CambiarPassword>
{
    public CambiarValidador()
    {
        RuleFor(x => x.PasswordActual).NotEmpty().MaximumLength(128);
        RuleFor(x => x.NuevaPassword).ValidarClave();
    }
}
