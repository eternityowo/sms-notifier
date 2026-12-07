namespace SmsNotifier.Api.Domain;

public class Customer
{
    public int Id { get; set; }

    public required string CreditNumber { get; set; }

    public required string Name { get; set; }

    public required PhoneNumber PhoneNr { get; set; }

    public decimal Amount { get; set; }

    public DateOnly DueDate { get; set; }

    public List<SmsMessage> Messages { get; set; } = [];
}
