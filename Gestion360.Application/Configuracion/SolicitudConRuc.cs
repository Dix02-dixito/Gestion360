namespace Gestion360.Application.Configuracion;

/// <summary>Omitir el campo conserva el RUC anterior. Enviar null o un valor vacío lo retira.</summary>
public abstract record SolicitudConRuc
{
    internal const string Patron = @"\A[0-9]{11}\z";
    internal bool RucEnviado { get; private init; }

    public string? Ruc
    {
        get;
        init
        {
            RucEnviado = true;
            field = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }
}
