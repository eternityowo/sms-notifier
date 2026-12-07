using System.Globalization;
using SmsNotifier.Api.Domain;

namespace SmsNotifier.Api.Sms.MessageBird;

public static class MessageBirdStatusReport
{
    public static SmsStatusReport? Parse(IQueryCollection query)
    {
        string? id = query["id"], reference = query["reference"], status = query["status"];
        if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(reference) || string.IsNullOrEmpty(status)
            || !DateTimeOffset.TryParse(query["statusDatetime"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var at))
        {
            return null;
        }

        var reason = query["statusReason"].ToString();
        return new SmsStatusReport(id, reference, ToSmsStatus(status), status, reason.Length > 0 ? reason : null, at);
    }

    private static SmsStatus ToSmsStatus(string status) => status switch
    {
        "delivered" => SmsStatus.Delivered,
        "delivery_failed" or "expired" => SmsStatus.Undelivered,
        _ => SmsStatus.Sent,
    };
}
