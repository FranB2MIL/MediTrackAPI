namespace Application.Settings;

public class BrevoSettings
{
    // Va en user-secrets / variables del App Service, nunca en el repo.
    public string ApiKey { get; set; } = string.Empty;

    // Tiene que ser un remitente verificado en Brevo.
    public string SenderEmail { get; set; } = string.Empty;

    public string SenderName { get; set; } = "MediTrack - Estado de Turno";

    public string BaseUrl { get; set; } = "https://api.brevo.com/v3/";
}