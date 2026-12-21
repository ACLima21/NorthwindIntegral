using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.AspNetCore.Identity.UI.Services;
using MimeKit;

namespace NorthwindWeb.Services;

public sealed class SmtpEmailSender : IEmailSender
{
    private readonly IConfiguration _config;
    public SmtpEmailSender(IConfiguration config) => _config = config;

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
        await client.ConnectAsync(host, port,
            SecureSocketOptions.StartTls);
        await client.AuthenticateAsync(user, password);
        await client.SendAsync(message);
        await client.DisconnectAsync(true);
    }
}