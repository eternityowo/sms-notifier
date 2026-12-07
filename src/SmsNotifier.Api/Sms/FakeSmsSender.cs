namespace SmsNotifier.Api.Sms;

public sealed class FakeSmsSender(ILogger<FakeSmsSender> logger) : ISmsSender
{
    public Task<SmsSendResult> SendAsync(SmsRequest request, CancellationToken cancellationToken)
    {
        logger.LogInformation("[FAKE SMS] To {Recipient} (ref {Reference}):\n{Body}",
            request.Recipient, request.Reference, request.Body);

        return Task.FromResult(new SmsSendResult($"fake-{Guid.NewGuid():N}", "sent"));
    }
}
