using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using ProjectReviewScheduling.Application.Common.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Text;
using System.Threading.Tasks;

namespace ProjectReviewScheduling.Infrastructure.Email
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _config;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration config, ILogger<EmailService> logger)
        {
            _config = config;
            _logger = logger;
        }

        public async Task SendAsync(string to, string subject, string body)
        {
            var smtpHost = _config["SmtpSettings:Host"];

            if (string.IsNullOrEmpty(smtpHost))
            {
                _logger.LogInformation("[EMAIL] To: {To} | Subject: {Subject} | Body: {Body}", to, subject, body);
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

            var mail = new MailMessage(from, to, subject, body) { IsBodyHtml = true };
            await client.SendMailAsync(mail);
            _logger.LogInformation("[EMAIL] Sent to {To}: {Subject}", to, subject);
        }
    }
}
