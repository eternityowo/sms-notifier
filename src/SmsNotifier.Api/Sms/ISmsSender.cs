using SmsNotifier.Api.Domain;

namespace SmsNotifier.Api.Sms;

public interface ISmsSender
{
    Task<SmsSendResult> SendAsync(SmsRequest request, CancellationToken cancellationToken);
}

public sealed record SmsRequest(PhoneNumber Recipient, string Body, string Reference);

public sealed record SmsSendResult(string ProviderMessageId, string ProviderStatus);

public sealed class SmsProviderException(string message, bool mayHaveBeenSent, Exception? innerException = null)
    : Exception(message, innerException)
{
    public bool MayHaveBeenSent { get; } = mayHaveBeenSent;
}
