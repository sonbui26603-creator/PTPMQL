namespace DemoMVC.Services;

public interface IAppEmailSender
{
    Task SendAsync(string recipient, string subject, string body);
}
