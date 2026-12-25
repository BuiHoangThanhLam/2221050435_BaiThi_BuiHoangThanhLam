namespace BaiThi2512.Services;

public interface IEmailSender
{
    Task SendEmailAsync(string email, string subject, string htmlMessage, CancellationToken cancellationToken = default);
}

public sealed class EmailDeliveryException(string message, Exception innerException)
    : Exception(message, innerException);
