namespace SmsNotifier.Api.Domain;

public enum SmsStatus
{
    Pending,

    Sent,

    Failed,

    Delivered,

    Undelivered,

    Unknown,
}

public class SmsMessage
{
    public int Id { get; set; }

    public int CustomerId { get; set; }

    public Customer Customer { get; set; } = null!;

    public TemplateType TemplateType { get; set; }

    public required PhoneNumber Recipient { get; set; }

    public required string Body { get; set; }

    public SmsStatus Status { get; set; }

    public string? ProviderMessageId { get; set; }

    public string? ProviderStatus { get; set; }

    public string? ProviderStatusReason { get; set; }

    public DateTime? ProviderStatusAtUtc { get; set; }

    public string? Error { get; set; }

    public string? TraceParent { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? SentAtUtc { get; set; }
}
