namespace SmsNotifier.Api.Sms.MessageBird;

public sealed class MessageBirdOptions
{
    public const string SectionName = "Sms:MessageBird";

    public string AccessKey { get; set; } = "";

    public string Originator { get; set; } = "CompanyName";

    public string BaseUrl { get; set; } = "https://rest.messagebird.com/";

    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(10);

    public TimeSpan RetryDelay { get; set; } = TimeSpan.FromMilliseconds(500);

    public string? ReportUrl { get; set; }

    public string SigningKey { get; set; } = "";
}
