using System.Net.Http.Json;
using Application.Common;
using Application.Interfaces;
using Application.Settings;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Email;

public class BrevoEmailSender : IEmailSender
{
    // Mismo nombre que se registra en AddEmailNotifications.
    public const string HttpClientName = "brevo";

    private readonly HttpClient _httpClient;
    private readonly BrevoSettings _settings;
    private readonly ILogger<BrevoEmailSender> _logger;

    public BrevoEmailSender(IHttpClientFactory httpClientFactory, IOptions<BrevoSettings> options, ILogger<BrevoEmailSender> logger)
    {
        _httpClient = httpClientFactory.CreateClient(HttpClientName);
        _settings = options.Value;
        _logger = logger;
    }

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_settings.ApiKey) || string.IsNullOrWhiteSpace(_settings.SenderEmail))
        {
            _logger.LogWarning("Brevo:ApiKey o Brevo:SenderEmail no están configurados: no se envía el mail '{Subject}' a {To}.", message.Subject, message.To);
            return;
        }

        using var response = await _httpClient.PostAsJsonAsync("smtp/email", new
        {
            sender = new { name = _settings.SenderName, email = _settings.SenderEmail },
            to = new[] { new { email = message.To } },
            subject = message.Subject,
            htmlContent = message.Html
        }, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new HttpRequestException($"Brevo respondió {(int)response.StatusCode}: {body}");
        }
    }
}