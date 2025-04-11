namespace Mohandseto.Repository.EmailServiceRepository
{
    public interface IEmailServiceRepository
    {
        Task SendEmail(string toEmail, string subject, string body);
    }
}