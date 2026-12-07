using System.Net.Http.Json;
using Application.Common;
using Application.Interfaces;
using Application.Settings;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Email;

public class ResendEmailSender : IEmailSender
{
    // Mismo nombre que se registra en AddEmailNotifications (como "pokeHttpClient" en el apunte).
    public const string HttpClientName = "resend";

    private readonly HttpClient _httpClient;
    private readonly ResendSettings _settings;
    private readonly ILogger<ResendEmailSender> _logger;

    public ResendEmailSender(IHttpClientFactory httpClientFactory, IOptions<ResendSettings> options, ILogger<ResendEmailSender> logger)
    {
        _httpClient = httpClientFactory.CreateClient(HttpClientName);
        _settings = options.Value;
        _logger = logger;
    }

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_settings.ApiKey))
        {
            _logger.LogWarning("Resend:ApiKey no está configurada: no se envía el mail '{Subject}' a {To}.", message.Subject, message.To);
            return;
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, "emails")
        {
            Content = JsonContent.Create(new
            {
                from = _settings.From,
                to = new[] { message.To },
                subject = message.Subject,
                html = message.Html
            })
        };
        // Mismo Id en cada reintento: si el primer intento llegó pero la respuesta se perdió, Resend no manda dos mails.
        request.Headers.Add("Idempotency-Key", message.Id.ToString());

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new HttpRequestException($"Resend respondió {(int)response.StatusCode}: {body}");
        }
    }
}