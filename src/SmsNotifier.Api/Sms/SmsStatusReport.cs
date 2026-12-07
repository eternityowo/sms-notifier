using SmsNotifier.Api.Domain;

namespace SmsNotifier.Api.Sms;

public sealed record SmsStatusReport(
    string ProviderMessageId,
    string Reference,
    SmsStatus Status,
    string ProviderStatus,
    string? ProviderStatusReason,
    DateTimeOffset StatusAt);
