using Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Polly.CircuitBreaker;

namespace Infrastructure.Email;

// Lee la cola y manda de a un mail. Corre fuera del request, así los reintentos no demoran la respuesta.
public class EmailDispatcherService : BackgroundService
{
    private readonly EmailQueue _queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<EmailDispatcherService> _logger;

    public EmailDispatcherService(EmailQueue queue, IServiceScopeFactory scopeFactory, ILogger<EmailDispatcherService> logger)
    {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var message in _queue.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                // El sender es scoped: se pide por mail desde un scope nuevo.
                using var scope = _scopeFactory.CreateScope();
                var sender = scope.ServiceProvider.GetRequiredService<IEmailSender>();
                await sender.SendAsync(message, stoppingToken);
            }
            catch (BrokenCircuitException)
            {
                _logger.LogWarning("Circuito abierto: se descarta el mail '{Subject}' para {To}.", message.Subject, message.To);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "No se pudo enviar el mail '{Subject}' a {To} después de los reintentos.", message.Subject, message.To);
            }
        }
    }
}