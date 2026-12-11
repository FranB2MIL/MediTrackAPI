namespace Application.Common;

public record EmailMessage(string To, string Subject, string Html)
{
    public Guid Id { get; } = Guid.NewGuid();
}