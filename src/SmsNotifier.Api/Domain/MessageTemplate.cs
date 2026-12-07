namespace SmsNotifier.Api.Domain;

public enum TemplateType
{
    Reminder = 1,

    DunningNotice = 2,

    Termination = 3,
}

public class MessageTemplate
{
    public static readonly IReadOnlyList<string> Placeholders = ["CreditNumber", "Name", "Amount", "DueDate"];

    public int Id { get; set; }

    public TemplateType Type { get; set; }

    public required string Body { get; set; }
}
