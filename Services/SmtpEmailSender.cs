using System.Net.Sockets;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.AspNetCore.Identity.UI.Services;
using MimeKit;

namespace NorthwindWeb.Services;

public sealed class SmtpEmailSender : IEmailSender
{
    private readonly IConfiguration _config;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(IConfiguration config, ILogger<SmtpEmailSender> logger)
    {
        _config = config;
        _logger = logger;
    }

    public async Task SendEmailAsync(
        string email, string subject, string htmlMessage)
    {
        var host = _config["Email:SmtpHost"]
            ?? throw new InvalidOperationException("Falta SmtpHost");
        var port = int.Parse(_config["Email:SmtpPort"] ?? "587");
        var user = _config["Email:Username"]
            ?? throw new InvalidOperationException("Falta Username");
        var password = _config["Email:Password"]
            ?? throw new InvalidOperationException("Falta Password");
        var name = _config["Email:FromName"] ?? "Northwind";

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(name, user));
        message.To.Add(MailboxAddress.Parse(email));
        message.Subject = subject;
        message.Body = new BodyBuilder { HtmlBody = htmlMessage }
            .ToMessageBody();

        using var client = new SmtpClient();
        // El reintento cubre solo la conexión. SendAsync no se repite:
        // si el servidor ya aceptó el mensaje, un segundo intento lo duplicaría.
        await ConnectAndAuthenticateAsync(client, host, port, user, password);
        await client.SendAsync(message);
        await client.DisconnectAsync(true);
    }

    private async Task ConnectAndAuthenticateAsync(
        SmtpClient client, string host, int port, string user, string password)
    {
        const int maxAttempts = 2;
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                if (!client.IsConnected)
                {
                    await client.ConnectAsync(host, port, SecureSocketOptions.StartTls);
                }

                if (!client.IsAuthenticated)
                {
                    await client.AuthenticateAsync(user, password);
                }

                return;
            }
            catch (Exception ex) when (attempt < maxAttempts && IsTransient(ex))
            {
                _logger.LogWarning(
                    "Conexión SMTP no disponible (intento {Attempt} de {Max}, {ExceptionType}).",
                    attempt,
                    maxAttempts,
                    ex.GetType().Name);

                if (client.IsConnected)
                {
                    try
                    {
                        await client.DisconnectAsync(false);
                    }
                    catch (Exception disconnectEx)
                    {
                        _logger.LogDebug(disconnectEx, "No se pudo cerrar la conexión SMTP fallida.");
                    }
                }

                await Task.Delay(TimeSpan.FromSeconds(1));
            }
        }
    }

    private static bool IsTransient(Exception ex)
    {
        for (var current = ex; current is not null; current = current.InnerException)
        {
            if (current is AuthenticationException)
            {
                return false;
            }

            if (current is IOException or TimeoutException or SocketException)
            {
                return true;
            }

            if (current is SmtpCommandException smtp
                && smtp.StatusCode is SmtpStatusCode.ServiceNotAvailable
                    or SmtpStatusCode.MailboxBusy
                    or SmtpStatusCode.InsufficientStorage)
            {
                return true;
            }
        }

        return false;
    }
}
