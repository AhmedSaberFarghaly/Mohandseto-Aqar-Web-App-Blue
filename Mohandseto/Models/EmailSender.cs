using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;

namespace Mohandseto.Models
{
    public interface IApplicationEmailSender
    {
        Task SendEmailAsync(string email, string subject, string htmlMessage);
    }

    public class EmailSender :  IApplicationEmailSender

    {
        // Your Gmail credentials
        private readonly string _email = "mohandsetoaqar@gmail.com";
        private readonly string _password = "your-app-password"; // Use App Password if 2FA is enabled

        public async Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            try
            {
                var smtpClient = new SmtpClient("smtp.gmail.com", 587)
                {
                    UseDefaultCredentials = false,
                    Credentials = new NetworkCredential(_email, _password),
                    EnableSsl = true
                };

                var mailMessage = new MailMessage
                {
                    From = new MailAddress(_email),
                    Subject = subject,
                    Body = htmlMessage,
                    IsBodyHtml = true
                };

                mailMessage.To.Add(email);

                await smtpClient.SendMailAsync(mailMessage);
            }
            catch (System.Exception ex)
            {
                // Log error or handle exception
                await Task.FromException(ex);
            }
        }

    }
}
