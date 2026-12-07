using Application.Common;

namespace Application.Interfaces;

// Cola en memoria: el request deja el mail acá y responde; un servicio en segundo plano lo envía.
public interface IEmailQueue
{
    bool TryEnqueue(EmailMessage message);
}