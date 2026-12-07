using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using ErrorOr;
using SmsNotifier.Api.Domain;

namespace SmsNotifier.Api.Notifications;

public sealed partial class TemplateRenderer
{
    private static readonly CultureInfo German = CultureInfo.GetCultureInfo("de-DE");

    [GeneratedRegex(@"\{(\w+)\}")]
    private static partial Regex PlaceholderRegex();

    public ErrorOr<string> Render(string template, Customer customer)
    {
        var unknown = FindUnknownPlaceholders(template);
        if (unknown.Count > 0)
        {
            return Errors.Template.UnknownPlaceholders(unknown);
        }

        return PlaceholderRegex().Replace(template, match =>
            match.Groups[1].Value.ToLowerInvariant() switch
            {
                "creditnumber" => customer.CreditNumber,
                "name" => customer.Name,
                "amount" => FormatAmount(customer.Amount),
                "duedate" => customer.DueDate.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture),
                _ => throw new UnreachableException(),
            });
    }

    public static IReadOnlyList<string> FindUnknownPlaceholders(string template) =>
        PlaceholderRegex().Matches(template)
            .Select(m => m.Groups[1].Value)
            .Where(name => !MessageTemplate.Placeholders.Contains(name, StringComparer.OrdinalIgnoreCase))
            .Distinct()
            .ToList();

    private static string FormatAmount(decimal amount) => amount.ToString("N2", German) + " €";
}
