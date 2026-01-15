using house_training_tracking.RequestObjects;
using MailKit.Net.Smtp;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using MimeKit;
using MimeKit.Utils;
using System.Net.Mail;
using System.Net.Mime;
using static System.Net.Mime.MediaTypeNames;
using static System.Net.WebRequestMethods;

namespace house_training_tracking.Services
{
    public class EmailService
    {
        private readonly IConfiguration _config;

        public EmailService(IConfiguration config)
        {
            _config = config;
        }

        public async Task<bool> SendEmail(EmailRequest request)
        {
            try
            {
                var config = _config.GetSection("EmailSettings");
                var email = config["SenderEmail"];

                var message = new MimeMessage();
                message.From.Add(new MailboxAddress(config["SenderName"], email));

                if (request.Recipients == null || request.Recipients.Count == 0)
                {
                    Console.WriteLine("[EmailService Warning] No recipients specified.");
                    return false;
                }

                if (request.IsAdmin)
                {
                    // Admin sending to individuals (assumed to be trainee or staff)
                    foreach (var recipient in request.Recipients)
                    {
                        message.To.Add(MailboxAddress.Parse(recipient));
                    }
                }
                else
                {
                    // Non-admin or batch email: use BCC if multiple
                    if (request.Recipients.Count > 1)
                    {
                        foreach (var recipient in request.Recipients)
                        {
                            message.Bcc.Add(MailboxAddress.Parse(recipient));
                        }
                    }
                    else
                    {
                        message.To.Add(MailboxAddress.Parse(request.Recipients.First()));
                    }
                }

                message.Cc.Add(MailboxAddress.Parse("Trainings@ohiohouse.gov"));
                message.Subject = request.Subject;

                var builder = new BodyBuilder();
                builder.HtmlBody = request.Body;

                // Embed seal if available
                var sealPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "login", "ClassicSeal.png");
                if (System.IO.File.Exists(sealPath))
                {
                    var image = builder.LinkedResources.Add(sealPath);
                    image.ContentId = "ClassicSeal.png"; // Must match HTML cid
                }
                else
                {
                    Console.WriteLine($"[EmailService Warning] Seal image not found at: {sealPath}");
                }

                message.Body = builder.ToMessageBody();

                using var client = new MailKit.Net.Smtp.SmtpClient();
                await client.ConnectAsync(config["SmtpServer"], int.Parse(config["SmtpPort"]), MailKit.Security.SecureSocketOptions.None);
                await client.SendAsync(message);
                await client.DisconnectAsync(true);

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[EmailService Error] {ex.Message}");
                return false;
            }
        }

    }
}
