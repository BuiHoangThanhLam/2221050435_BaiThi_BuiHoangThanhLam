using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using System.Net.Sockets;

namespace BaiThi2512.Services;

public sealed class EmailSender(
    IOptions<SmtpSettings> options,
    ILogger<EmailSender> logger) : IEmailSender
{
    public async Task SendEmailAsync(
        string email, string subject, string htmlMessage, CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.Server) ||
            string.IsNullOrWhiteSpace(settings.SenderEmail) ||
            string.IsNullOrWhiteSpace(settings.AppPassword))
        {
            logger.LogWarning("SMTP chưa được cấu hình đầy đủ trong user-secrets.");
            throw new EmailDeliveryException(
                "Thiếu cấu hình SMTP trong user-secrets.",
                new InvalidOperationException("SMTP configuration is incomplete."));
        }

        try
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(settings.SenderName, settings.SenderEmail));
            message.To.Add(MailboxAddress.Parse(email));
            message.Subject = subject;
            message.Body = new BodyBuilder { HtmlBody = htmlMessage }.ToMessageBody();

            using var client = new SmtpClient();
            var socketOptions = settings.Port switch
            {
                587 => SecureSocketOptions.StartTls,
                465 => SecureSocketOptions.SslOnConnect,
                _ => settings.EnableSsl ? SecureSocketOptions.StartTlsWhenAvailable : SecureSocketOptions.None
            };

            await client.ConnectAsync(settings.Server, settings.Port, socketOptions, cancellationToken);
            await client.AuthenticateAsync(settings.SenderEmail, settings.AppPassword, cancellationToken);
            await client.SendAsync(new SmtpSendRequest(message), cancellationToken);
            await client.DisconnectAsync(true, cancellationToken);
        }
        catch (Exception exception) when (
            exception is SmtpCommandException or SmtpProtocolException or MailKit.Security.AuthenticationException
                or IOException or SocketException or TimeoutException or ArgumentException or FormatException
                or MimeKit.ParseException)
        {
            logger.LogError(exception, "Không gửi được email SMTP tới {Recipient}.", email);
            throw new EmailDeliveryException("Không thể gửi email xác thực vào lúc này.", exception);
        }
    }
}
