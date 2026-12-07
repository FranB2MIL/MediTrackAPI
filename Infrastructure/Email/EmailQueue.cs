using System.Threading.Channels;
using Application.Common;
using Application.Interfaces;

namespace Infrastructure.Email;

// Cola en memoria (Channel). Singleton: la comparten los requests (escriben) y el dispatcher (lee).
public class EmailQueue : IEmailQueue
{
    private readonly Channel<EmailMessage> _channel = Channel.CreateUnbounded<EmailMessage>();

    public ChannelReader<EmailMessage> Reader => _channel.Reader;

    public bool TryEnqueue(EmailMessage message) => _channel.Writer.TryWrite(message);
}