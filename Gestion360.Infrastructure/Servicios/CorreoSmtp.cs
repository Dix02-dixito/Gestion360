using Gestion360.Application;
using Gestion360.Application.Acceso;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace Gestion360.Infrastructure.Servicios;

public sealed class OpcionesSmtp
{
    public string? Host { get; set; }
    public int Puerto { get; set; } = 587;
    public string? Remitente { get; set; }
    public string? Usuario { get; set; }
    public string? Password { get; set; }
}

public sealed class CorreoSmtp(OpcionesSmtp opciones) : ICorreo
{
    public void ComprobarConfiguracion()
    {
        if (string.IsNullOrWhiteSpace(opciones.Host) || opciones.Puerto is < 1 or > 65535 ||
            string.IsNullOrEmpty(opciones.Remitente) || !MailboxAddress.TryParse(opciones.Remitente, out _) ||
            (!string.IsNullOrEmpty(opciones.Usuario) && string.IsNullOrWhiteSpace(opciones.Password)))
            throw new ErrorApi(503, "El servicio de correo no está configurado.");
    }

    public async Task EnviarCodigo(string correo, string codigo, CancellationToken ct)
    {
        ComprobarConfiguracion();
        var mensaje = new MimeMessage();
        mensaje.From.Add(MailboxAddress.Parse(opciones.Remitente!));
        mensaje.To.Add(MailboxAddress.Parse(correo));
        mensaje.Subject = "Recupera el acceso a Gestión360";
        mensaje.Body = new TextPart("plain")
        {
            Text = $"Tu código de recuperación es {codigo}. Vence en 10 minutos. Si no lo solicitaste, ignora este mensaje."
        };
        using var cliente = new SmtpClient { Timeout = 15000 };
        var tls = opciones.Puerto == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;
        try
        {
            await cliente.ConnectAsync(opciones.Host!, opciones.Puerto, tls, ct);
            if (!string.IsNullOrEmpty(opciones.Usuario))
                await cliente.AuthenticateAsync(opciones.Usuario, opciones.Password!, ct);
            await cliente.SendAsync(new SmtpSendRequest(mensaje), ct);
            await cliente.DisconnectAsync(true, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            throw new ErrorApi(503, "No se pudo enviar el correo. Intenta más tarde.");
        }
    }
}
