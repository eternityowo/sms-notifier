using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace SmsNotifier.Api.Sms.MessageBird;

public sealed class MessageBirdSignature(IOptionsMonitor<MessageBirdOptions> options, TimeProvider timeProvider)
{
    public const string HeaderName = "MessageBird-Signature-JWT";

    private static readonly TimeSpan ClockSkew = TimeSpan.FromSeconds(30);

    public bool IsValid(string? jwt, string url, ReadOnlySpan<byte> body)
    {
        var key = options.CurrentValue.SigningKey;
        if (string.IsNullOrEmpty(jwt) || string.IsNullOrEmpty(key))
        {
            return false;
        }

        var parts = jwt.Split('.');
        if (parts.Length != 3)
        {
            return false;
        }

        try
        {
            using var header = JsonDocument.Parse(Base64Url.DecodeFromChars(parts[0]));
            if (GetString(header, "alg") != "HS256")
            {
                return false;
            }

            var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(key), Encoding.ASCII.GetBytes($"{parts[0]}.{parts[1]}"));
            if (!CryptographicOperations.FixedTimeEquals(expected, Base64Url.DecodeFromChars(parts[2])))
            {
                return false;
            }

            using var claims = JsonDocument.Parse(Base64Url.DecodeFromChars(parts[1]));
            var now = timeProvider.GetUtcNow();

            return GetString(claims, "iss") == "MessageBird"
                   && GetTime(claims, "nbf") is { } nbf && now >= nbf - ClockSkew
                   && GetTime(claims, "exp") is { } exp && now < exp + ClockSkew
                   && HashEquals(GetString(claims, "url_hash"), Encoding.UTF8.GetBytes(url))
                   && PayloadHashMatches(GetString(claims, "payload_hash"), body);
        }
        catch (Exception ex) when (ex is FormatException or JsonException or InvalidOperationException)
        {
            return false;
        }
    }

    private static bool PayloadHashMatches(string? payloadHash, ReadOnlySpan<byte> body) =>
        body.IsEmpty ? payloadHash is null : HashEquals(payloadHash, body);

    private static bool HashEquals(string? hexHash, ReadOnlySpan<byte> data) =>
        hexHash is not null && string.Equals(hexHash, Convert.ToHexStringLower(SHA256.HashData(data)), StringComparison.OrdinalIgnoreCase);

    private static string? GetString(JsonDocument json, string name) =>
        json.RootElement.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static DateTimeOffset? GetTime(JsonDocument json, string name) =>
        json.RootElement.TryGetProperty(name, out var value) && value.TryGetInt64(out var seconds)
            ? DateTimeOffset.FromUnixTimeSeconds(seconds)
            : null;
}
