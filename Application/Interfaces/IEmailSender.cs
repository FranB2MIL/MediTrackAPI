using Application.Common;

namespace Application.Interfaces;

// Manda UN mail al proveedor. Lanza excepción si no pudo (las policies de Polly viven en la implementación).
public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}