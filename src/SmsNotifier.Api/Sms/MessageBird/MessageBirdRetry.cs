using System.Net;
using Microsoft.Extensions.Http.Resilience;
using Polly;

namespace SmsNotifier.Api.Sms.MessageBird;

public static class MessageBirdRetry
{
    public static bool RequestNotSent(HttpRequestException ex) =>
        ex.HttpRequestError is HttpRequestError.NameResolutionError
            or HttpRequestError.ConnectionError
            or HttpRequestError.SecureConnectionError
            or HttpRequestError.ProxyTunnelError;

    public static bool ShouldRetry(Outcome<HttpResponseMessage> outcome) => outcome switch
    {
        { Exception: HttpRequestException ex } => RequestNotSent(ex),
        { Result.StatusCode: HttpStatusCode.TooManyRequests } => true,
        _ => false,
    };

    public static HttpRetryStrategyOptions Options(TimeSpan delay) => new()
    {
        MaxRetryAttempts = 2,
        Delay = delay,
        BackoffType = DelayBackoffType.Exponential,
        UseJitter = true,
        ShouldHandle = args => ValueTask.FromResult(ShouldRetry(args.Outcome)),
    };
}
