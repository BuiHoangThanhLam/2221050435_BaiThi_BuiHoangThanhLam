namespace BaiThi2512.Services;

public sealed class SmtpSettings
{
    public string Server { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public string SenderEmail { get; set; } = string.Empty;
    public string SenderName { get; set; } = "HUMG";
    public string AppPassword { get; set; } = string.Empty;
    public bool EnableSsl { get; set; } = true;
}
