namespace Application.Settings;

public class ResendSettings
{
    // Va en user-secrets / secrets del environment, nunca en el repo.
    public string ApiKey { get; set; } = string.Empty;

    // Sin dominio verificado Resend solo deja usar este remitente de prueba.
    public string From { get; set; } = "MediTrack <onboarding@resend.dev>";

    public string BaseUrl { get; set; } = "https://api.resend.com/";
}