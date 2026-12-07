using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace SmsNotifier.Api.Sms.MessageBird;

public sealed class MessageBirdSmsSender(
    HttpClient httpClient,
    IOptionsMonitor<MessageBirdOptions> options,
    ILogger<MessageBirdSmsSender> logger) : ISmsSender
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public async Task<SmsSendResult> SendAsync(SmsRequest request, CancellationToken cancellationToken)
    {
        var payload = new CreateMessageRequest(
            Originator: options.CurrentValue.Originator,
            Recipients: [request.Recipient.Msisdn],
            Body: request.Body,
            Reference: request.Reference,
            Datacoding: "auto",
            ReportUrl: string.IsNullOrWhiteSpace(options.CurrentValue.ReportUrl) ? null : options.CurrentValue.ReportUrl);

        HttpResponseMessage response;
        try
        {
            response = await httpClient.PostAsJsonAsync("messages", payload, JsonOptions, cancellationToken);
        }
        catch (HttpRequestException ex) when (MessageBirdRetry.RequestNotSent(ex))
        {
            throw new SmsProviderException("MessageBird could not be reached.", mayHaveBeenSent: false, ex);
        }
        catch (HttpRequestException ex)
        {
            throw new SmsProviderException("Connection to MessageBird broke after the request was sent.", mayHaveBeenSent: true, ex);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new SmsProviderException("MessageBird did not answer in time.", mayHaveBeenSent: true, ex);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                var error = await ReadErrorAsync(response, cancellationToken);
                logger.LogWarning("MessageBird returned {StatusCode}: {Error}", (int)response.StatusCode, error);
                throw new SmsProviderException(
                    $"MessageBird returned {(int)response.StatusCode}: {error}",
                    mayHaveBeenSent: (int)response.StatusCode >= 500);
            }

            var created = await response.Content.ReadFromJsonAsync<CreateMessageResponse>(JsonOptions, cancellationToken);
            if (created is null || string.IsNullOrEmpty(created.Id))
            {
                throw new SmsProviderException("MessageBird returned a response without a message id.", mayHaveBeenSent: true);
            }

            var status = created.Recipients?.Items?.FirstOrDefault()?.Status ?? "unknown";
            return new SmsSendResult(created.Id, status);
        }
    }

    private static async Task<string> ReadErrorAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var raw = await response.Content.ReadAsStringAsync(cancellationToken);
        try
        {
            var parsed = JsonSerializer.Deserialize<ErrorResponse>(raw, JsonOptions);
            if (parsed?.Errors is { Count: > 0 } errors)
            {
                return string.Join("; ", errors.Select(e => e.Description));
            }
        }
        catch (JsonException)
        {
        }

        return raw.Length > 500 ? raw[..500] : raw;
    }

    private sealed record CreateMessageRequest(
        string Originator,
        IReadOnlyList<string> Recipients,
        string Body,
        string? Reference,
        string? Datacoding,
        string? ReportUrl);

    private sealed record CreateMessageResponse(string Id, RecipientsInfo? Recipients);

    private sealed record RecipientsInfo(IReadOnlyList<RecipientItem>? Items);

    private sealed record RecipientItem(string? Status);

    private sealed record ErrorResponse(IReadOnlyList<ErrorItem>? Errors);

    private sealed record ErrorItem(int Code, string? Description, string? Parameter);
}
