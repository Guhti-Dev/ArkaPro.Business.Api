namespace ArkaPro.Business.Infrastructure.Settings;

/// <summary>
/// arkapro-notification-api. Na VPS: Notification__BaseUrl=http://arkapro-notification-api:8080
/// (rede interna do Docker) e Notification__ApiKey (= Auth__ApiKey de lá).
/// Sem BaseUrl, os e-mails não saem (só ficam no log).
/// </summary>
public class NotificationSettings
{
    public string BaseUrl { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
}
