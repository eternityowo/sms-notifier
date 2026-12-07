using System.ComponentModel.DataAnnotations;
using SmsNotifier.Api.Domain;
using SmsNotifier.Api.Notifications;

namespace SmsNotifier.Api.Api;

public sealed record SendSmsRequest
{
    [Required, MaxLength(32)]
    public string CreditNumber { get; init => field = value?.Trim() ?? string.Empty; } = string.Empty;

    [EnumDataType(typeof(TemplateType))]
    public TemplateType Template { get; init; }
}

public sealed record UpdateTemplateRequest([Required, MaxLength(1000)] string Body) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var unknown = TemplateRenderer.FindUnknownPlaceholders(Body ?? "");
        if (unknown.Count > 0)
        {
            yield return new ValidationResult(
                $"Unknown placeholders: {string.Join(", ", unknown)}. Allowed: {string.Join(", ", MessageTemplate.Placeholders)}.",
                [nameof(Body)]);
        }
    }
}

public sealed record SmsMessageDto(
    int Id,
    string CreditNumber,
    TemplateType Template,
    string Recipient,
    string Body,
    SmsStatus Status,
    string? ProviderMessageId,
    string? ProviderStatus,
    string? ProviderStatusReason,
    DateTime? ProviderStatusAtUtc,
    string? Error,
    DateTime CreatedAtUtc,
    DateTime? SentAtUtc)
{
    public static SmsMessageDto From(SmsMessage m, string creditNumber) => new(
        m.Id, creditNumber, m.TemplateType, m.Recipient.Value, m.Body, m.Status,
        m.ProviderMessageId, m.ProviderStatus, m.ProviderStatusReason, m.ProviderStatusAtUtc,
        m.Error, m.CreatedAtUtc, m.SentAtUtc);
}

public sealed record CustomerDto(string CreditNumber, string Name, string PhoneNr, decimal Amount, DateOnly DueDate);

public sealed record TemplateDto(TemplateType Type, string Body);
