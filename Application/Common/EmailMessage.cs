namespace Application.Common;

// Un mail ya armado. El Id se manda como Idempotency-Key: si Polly reintenta, Resend no duplica el envío.
public record EmailMessage(string To, string Subject, string Html)
{
    public Guid Id { get; } = Guid.NewGuid();
}