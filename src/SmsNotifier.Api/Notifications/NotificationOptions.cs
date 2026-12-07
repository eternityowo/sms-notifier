namespace SmsNotifier.Api.Notifications;

public sealed class NotificationOptions
{
    public const string SectionName = "Notifications";

    public TimeSpan DuplicateWindow { get; set; } = TimeSpan.FromHours(24);
}
