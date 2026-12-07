using Microsoft.EntityFrameworkCore;
using SmsNotifier.Api.Domain;

namespace SmsNotifier.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();

    public DbSet<MessageTemplate> Templates => Set<MessageTemplate>();

    public DbSet<SmsMessage> SmsMessages => Set<SmsMessage>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<PhoneNumber>()
            .HaveConversion<PhoneNumberConverter>()
            .HaveMaxLength(16);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Customer>(e =>
        {
            e.HasIndex(c => c.CreditNumber).IsUnique();
            e.Property(c => c.CreditNumber).HasMaxLength(32);
            e.Property(c => c.Name).HasMaxLength(200);
            e.Property(c => c.Amount).HasPrecision(18, 2);
            e.ToTable(t => t.HasCheckConstraint("CK_Customers_PhoneNr_E164", E164Check(nameof(Customer.PhoneNr))));
        });

        modelBuilder.Entity<MessageTemplate>(e =>
        {
            e.HasIndex(t => t.Type).IsUnique();
            e.Property(t => t.Type).HasConversion<string>().HasMaxLength(32);
            e.Property(t => t.Body).HasMaxLength(1000);
        });

        modelBuilder.Entity<SmsMessage>(e =>
        {
            e.Property(m => m.TemplateType).HasConversion<string>().HasMaxLength(32);
            e.Property(m => m.Status).HasConversion<string>().HasMaxLength(16);
            e.Property(m => m.ProviderMessageId).HasMaxLength(64);
            e.Property(m => m.ProviderStatus).HasMaxLength(32);
            e.Property(m => m.ProviderStatusReason).HasMaxLength(64);
            e.Property(m => m.Error).HasMaxLength(1000);
            e.Property(m => m.TraceParent).HasMaxLength(55);
            e.ToTable(t => t.HasCheckConstraint("CK_SmsMessages_Recipient_E164", E164Check(nameof(SmsMessage.Recipient))));

            e.HasOne(m => m.Customer)
                .WithMany(c => c.Messages)
                .HasForeignKey(m => m.CustomerId);

            e.HasIndex(m => new { m.CustomerId, m.TemplateType, m.CreatedAtUtc });
        });

        SeedData.Apply(modelBuilder);
    }

    private static string E164Check(string column) =>
        $"[{column}] LIKE '+[1-9]%' AND [{column}] NOT LIKE '+%[^0-9]%' AND LEN([{column}]) BETWEEN 9 AND 16";
}
