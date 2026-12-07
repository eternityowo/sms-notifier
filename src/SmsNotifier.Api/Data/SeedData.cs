using Microsoft.EntityFrameworkCore;
using SmsNotifier.Api.Domain;

namespace SmsNotifier.Api.Data;

public static class SeedData
{
    public static void Apply(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MessageTemplate>().HasData(
            new MessageTemplate
            {
                Id = 1,
                Type = TemplateType.Reminder,
                Body = "{CreditNumber}\nDear {Name},\nplease pay back the amount of {Amount} by {DueDate}.\nKind regards,\nCompanyName",
            },
            new MessageTemplate
            {
                Id = 2,
                Type = TemplateType.DunningNotice,
                Body = "{CreditNumber}\nDear {Name},\nwe have not received your payment of {Amount}, due on {DueDate}. "
                     + "Please pay now to avoid further costs.\nKind regards,\nCompanyName",
            },
            new MessageTemplate
            {
                Id = 3,
                Type = TemplateType.Termination,
                Body = "{CreditNumber}\nDear {Name},\nthe amount of {Amount}, due on {DueDate}, is still unpaid. "
                     + "We are therefore terminating your loan agreement. You will receive a letter with details.\nKind regards,\nCompanyName",
            });

        modelBuilder.Entity<Customer>().HasData(
            new Customer
            {
                Id = 1,
                CreditNumber = "CR-100001",
                Name = "Max Mustermann",
                PhoneNr = Phone("+4915100000001"),
                Amount = 250.00m,
                DueDate = new DateOnly(2026, 12, 15),
            },
            new Customer
            {
                Id = 2,
                CreditNumber = "CR-100002",
                Name = "Erika Musterfrau",
                PhoneNr = Phone("+4915100000002"),
                Amount = 1234.56m,
                DueDate = new DateOnly(2026, 11, 30),
            },
            new Customer
            {
                Id = 3,
                CreditNumber = "CR-100003",
                Name = "Jörg Schäfer",
                PhoneNr = Phone("+4915100000003"),
                Amount = 89.90m,
                DueDate = new DateOnly(2026, 10, 31),
            });
    }

    private static PhoneNumber Phone(string value) => PhoneNumber.Create(value).Value;
}
