using MTMS.Application.Models.Email;

namespace MTMS.Application.Interfaces;

public interface IEmailService
{
    Task SendEmailAsync(
        EmailMessage message,
        CancellationToken cancellationToken = default);
}