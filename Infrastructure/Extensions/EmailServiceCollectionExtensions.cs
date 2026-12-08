using System.Net;
using System.Net.Http.Headers;
using Application.Interfaces;
using Application.Settings;
using Infrastructure.Email;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly;
using Polly.Extensions.Http;
using Polly.Timeout;

namespace Infrastructure.Extensions;

public static class EmailServiceCollectionExtensions
{
    public static IServiceCollection AddEmailNotifications(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<ResendSettings>(configuration.GetSection("Resend"));
        services.AddScoped<IEmailSender, ResendEmailSender>();
        services.AddSingleton<EmailQueue>();
        services.AddSingleton<IEmailQueue>(sp => sp.GetRequiredService<EmailQueue>());
        services.AddHostedService<EmailDispatcherService>();

        var logger = LoggerFactory.Create(builder => builder.AddConsole()).CreateLogger("EmailResilience");

        // Qué cuenta como falla: red caída, 5xx, 408, timeout y 429. Un 401 o 422 NO se reintenta.
        PolicyBuilder<HttpResponseMessage> Transient() =>
            HttpPolicyExtensions.HandleTransientHttpError()
                .Or<TimeoutRejectedException>()
                .OrResult(r => r.StatusCode == HttpStatusCode.TooManyRequests);

        // Estas tres policies se crean UNA vez, acá. Por eso el breaker es compartido por todos los envíos.

        // Retry: 3 reintentos, backoff 2^n (2 s, 4 s y 8 s).
        var retryPolicy = Transient().WaitAndRetryAsync(
            3,
            attempt => TimeSpan.FromSeconds(Math.Pow(2, attempt)),
            (outcome, delay, attempt, _) =>
                logger.LogWarning("Reintento {Attempt}/3 del mail en {Delay}s.", attempt, delay.TotalSeconds));

        // Circuit breaker: 4 fallas seguidas lo abren 30 s (falla al instante, sin llamar a Resend).
        var breakerPolicy = Transient().CircuitBreakerAsync(
            4,
            TimeSpan.FromSeconds(30),
            (_, duration) => logger.LogError("Circuit breaker ABIERTO por {Seconds}s.", duration.TotalSeconds),
            () => logger.LogInformation("Circuit breaker CERRADO."),
            () => logger.LogInformation("Circuit breaker SEMIABIERTO."));

        // Timeout: 10 s por intento.
        var timeoutPolicy = Policy.TimeoutAsync<HttpResponseMessage>(TimeSpan.FromSeconds(10));

        // El primer AddPolicyHandler es el de AFUERA: retry envuelve al breaker y el breaker al timeout.
        services.AddHttpClient(ResendEmailSender.HttpClientName, (sp, client) =>
            {
                var settings = sp.GetRequiredService<IOptions<ResendSettings>>().Value;
                client.BaseAddress = new Uri(settings.BaseUrl);
                if (!string.IsNullOrWhiteSpace(settings.ApiKey))
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiKey);
            })
            .AddPolicyHandler(retryPolicy)
            .AddPolicyHandler(breakerPolicy)
            .AddPolicyHandler(timeoutPolicy);

        return services;
    }
}