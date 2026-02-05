using SendGrid;
using SendGrid.Helpers.Mail;

namespace OpenskyHRM.Services;

public class SendGridEmailService : IEmailService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<SendGridEmailService> _logger;

    public SendGridEmailService(IConfiguration configuration, ILogger<SendGridEmailService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<bool> SendWelcomeEmailAsync(string toEmail, string companyName, string username, string password, string loginUrl)
    {
        var subject = $"Welcome to OpenskyHRM - Your Login Credentials";
        
        var htmlContent = $@"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {{ font-family: 'Segoe UI', Arial, sans-serif; line-height: 1.6; color: #333; }}
        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
        .header {{ background: linear-gradient(135deg, #E53935, #1565C0); padding: 30px; text-align: center; border-radius: 10px 10px 0 0; }}
        .header h1 {{ color: white; margin: 0; font-size: 28px; }}
        .content {{ background: #f9f9f9; padding: 30px; border-radius: 0 0 10px 10px; }}
        .credentials {{ background: white; padding: 20px; border-radius: 8px; margin: 20px 0; border-left: 4px solid #1565C0; }}
        .credentials p {{ margin: 10px 0; }}
        .credentials strong {{ color: #1565C0; }}
        .btn {{ display: inline-block; background: #E53935; color: white; padding: 15px 30px; text-decoration: none; border-radius: 5px; margin: 20px 0; }}
        .footer {{ text-align: center; padding: 20px; color: #666; font-size: 12px; }}
        .warning {{ background: #fff3cd; padding: 15px; border-radius: 5px; margin: 20px 0; border-left: 4px solid #ffc107; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>Welcome to OpenskyHRM!</h1>
        </div>
        <div class='content'>
            <p>Dear {companyName} Team,</p>
            <p>Your OpenskyHRM account has been successfully created. You can now start your <strong>30-day free trial</strong> and explore all our features.</p>
            
            <div class='credentials'>
                <h3 style='margin-top: 0; color: #333;'>Your Login Credentials</h3>
                <p><strong>Login URL:</strong> <a href='{loginUrl}'>{loginUrl}</a></p>
                <p><strong>Username:</strong> {username}</p>
                <p><strong>Email:</strong> {toEmail}</p>
                <p><strong>Password:</strong> {password}</p>
            </div>

            <div class='warning'>
                <strong>Important:</strong> For security reasons, please change your password after your first login.
            </div>

            <p style='text-align: center;'>
                <a href='{loginUrl}' class='btn'>Login to Your Account</a>
            </p>

            <p>If you have any questions, our support team is here to help.</p>
            <p>Best regards,<br>The OpenskyHRM Team</p>
        </div>
        <div class='footer'>
            <p>&copy; 2026 OpenskyHRM. All rights reserved.</p>
            <p>This email was sent to {toEmail}</p>
        </div>
    </div>
</body>
</html>";

        return await SendEmailAsync(toEmail, subject, htmlContent);
    }

    public async Task<bool> SendEmailAsync(string toEmail, string subject, string htmlContent)
    {
        try
        {
            var apiKey = _configuration["SendGrid:ApiKey"];
            var fromEmail = _configuration["SendGrid:FromEmail"] ?? "dlbn.work@gmail.com";
            var fromName = _configuration["SendGrid:FromName"] ?? "OpenskyHRM";

            if (string.IsNullOrEmpty(apiKey))
            {
                _logger.LogWarning("SendGrid API key not configured. Email not sent to {Email}", toEmail);
                // In development, log the email content instead of sending
                _logger.LogInformation("Would send email to {Email} with subject: {Subject}", toEmail, subject);
                return true; // Return true for testing purposes
            }

            var client = new SendGridClient(apiKey);
            var from = new EmailAddress(fromEmail, fromName);
            var to = new EmailAddress(toEmail);
            var msg = MailHelper.CreateSingleEmail(from, to, subject, null, htmlContent);
            
            var response = await client.SendEmailAsync(msg);
            
            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation("Email sent successfully to {Email}", toEmail);
                return true;
            }
            else
            {
                var body = await response.Body.ReadAsStringAsync();
                _logger.LogError("Failed to send email to {Email}. Status: {Status}, Body: {Body}", 
                    toEmail, response.StatusCode, body);
                return false;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending email to {Email}", toEmail);
            return false;
        }
    }
}
