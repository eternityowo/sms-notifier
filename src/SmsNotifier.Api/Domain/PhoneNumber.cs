using System.Text.RegularExpressions;
using ErrorOr;

namespace SmsNotifier.Api.Domain;

public sealed partial record PhoneNumber
{
    private PhoneNumber(string value) => Value = value;

    public string Value { get; }

    public string Msisdn => Value[1..];

    [GeneratedRegex(@"^\+[1-9]\d{7,14}$")]
    private static partial Regex E164Regex();

    [GeneratedRegex(@"[\s\-().]")]
    private static partial Regex SeparatorsRegex();

    public static ErrorOr<PhoneNumber> Create(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return Errors.PhoneNumber.Empty;
        }

        var normalized = SeparatorsRegex().Replace(input, "");
        if (normalized.StartsWith("00", StringComparison.Ordinal))
        {
            normalized = "+" + normalized[2..];
        }

        return E164Regex().IsMatch(normalized)
            ? new PhoneNumber(normalized)
            : Errors.PhoneNumber.Invalid(input);
    }

    public override string ToString() => Value;
}
