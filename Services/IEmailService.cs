namespace OpenskyHRM.Services;

public interface IEmailService
{
    Task<bool> SendWelcomeEmailAsync(string toEmail, string companyName, string username, string password, string loginUrl);
    Task<bool> SendEmailAsync(string toEmail, string subject, string htmlContent);
}
