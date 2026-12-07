using ErrorOr;

namespace SmsNotifier.Api.Domain;

public static class Errors
{
    public static class Customer
    {
        public static Error NotFound(string creditNumber) => Error.NotFound(
            code: "Customer.NotFound",
            description: $"Customer with credit number '{creditNumber}' was not found.");
    }

    public static class PhoneNumber
    {
        public static readonly Error Empty = Error.Validation(
            code: "PhoneNumber.Empty",
            description: "Phone number is required.");

        public static Error Invalid(string input) => Error.Validation(
            code: "PhoneNumber.Invalid",
            description: $"'{input}' is not a valid international phone number (E.164, e.g. +4915112345678).");
    }

    public static class Template
    {
        public static Error NotFound(TemplateType type) => Error.NotFound(
            code: "Template.NotFound",
            description: $"Template '{type}' was not found.");

        public static Error UnknownPlaceholders(IEnumerable<string> placeholders) => Error.Failure(
            code: "Template.UnknownPlaceholders",
            description: $"Template contains unknown placeholders: {string.Join(", ", placeholders)}. "
                         + $"Allowed: {string.Join(", ", MessageTemplate.Placeholders)}.");
    }

    public static class Sms
    {
        public static Error AlreadySent(TemplateType type, TimeSpan window) => Error.Conflict(
            code: "Sms.AlreadySent",
            description: $"Template '{type}' was already sent to this customer within the last {window}.");
    }
}
