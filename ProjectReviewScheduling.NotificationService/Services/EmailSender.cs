using System.Net;
using System.Net.Mail;

namespace ProjectReviewScheduling.NotificationService.Services;

public interface IEmailSender
{
    Task SendAsync(string to, string subject, string htmlBody);
}

// Sends via SMTP when configured; otherwise logs the email (dev default), so the
// service works out-of-the-box without an SMTP account.
public class EmailSender : IEmailSender
{
    private readonly IConfiguration _config;
    private readonly ILogger<EmailSender> _logger;

    public EmailSender(IConfiguration config, ILogger<EmailSender> logger)
    {
        _config = config;
        _logger = logger;
    }

    public async Task SendAsync(string to, string subject, string htmlBody)
    {
        var smtpHost = _config["SmtpSettings:Host"];

        if (string.IsNullOrEmpty(smtpHost))
        {
            _logger.LogInformation("[EMAIL] To: {To} | Subject: {Subject}", to, subject);
            return;
        }

        var port = int.Parse(_config["SmtpSettings:Port"] ?? "587");
        var user = _config["SmtpSettings:Username"]!;
        var pass = _config["SmtpSettings:Password"]!;
        var from = _config["SmtpSettings:From"] ?? user;

        using var client = new SmtpClient(smtpHost, port)
        {
            Credentials = new NetworkCredential(user, pass),
            EnableSsl = true
        };

        var mail = new MailMessage(from, to, subject, htmlBody) { IsBodyHtml = true };
        await client.SendMailAsync(mail);
        _logger.LogInformation("[EMAIL] Sent to {To}: {Subject}", to, subject);
    }
}
