using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;

namespace DemoMVC.Services;

public sealed class SmtpEmailSender(IOptions<SmtpSettings> options) : IAppEmailSender
{
    public async Task SendAsync(string recipient, string subject, string body)
    {
        var settings = options.Value;
        var hasUsername = !string.IsNullOrWhiteSpace(settings.Username);
        var hasPassword = !string.IsNullOrWhiteSpace(settings.Password);
        if (string.IsNullOrWhiteSpace(settings.Host)
            || string.IsNullOrWhiteSpace(settings.FromEmail)
            || settings.Port is < 1 or > 65535
            || hasUsername != hasPassword
            || (hasUsername && !settings.EnableSsl))
        {
            throw new InvalidOperationException(
                "SMTP chưa được cấu hình hợp lệ. Hãy kiểm tra host, port, email gửi, cặp username/password và bật TLS khi xác thực.");
        }

        MailAddress fromAddress;
        try
        {
            fromAddress = new MailAddress(settings.FromEmail, settings.FromName);
        }
        catch (FormatException exception)
        {
            throw new InvalidOperationException("Smtp:FromEmail không phải địa chỉ email hợp lệ.", exception);
        }

        using var message = new MailMessage
        {
            From = fromAddress,
            Subject = subject,
            Body = body,
            IsBodyHtml = false
        };
        message.To.Add(new MailAddress(recipient));

        using var client = new SmtpClient(settings.Host, settings.Port)
        {
            EnableSsl = settings.EnableSsl,
            DeliveryMethod = SmtpDeliveryMethod.Network,
            Timeout = 15000
        };

        if (hasUsername)
            client.Credentials = new NetworkCredential(settings.Username, settings.Password);

        await client.SendMailAsync(message);
    }
}
