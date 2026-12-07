using System.Diagnostics;
using ErrorOr;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SmsNotifier.Api.Data;
using SmsNotifier.Api.Domain;
using SmsNotifier.Api.Sms;

namespace SmsNotifier.Api.Notifications;

public sealed class NotificationService(
    AppDbContext db,
    IDbContextFactory<AppDbContext> dbFactory,
    ISmsSender smsSender,
    TemplateRenderer renderer,
    TimeProvider timeProvider,
    IOptionsSnapshot<NotificationOptions> options,
    ILogger<NotificationService> logger)
{
    public async Task<ErrorOr<SmsMessage>> SendSmsAsync(string creditNumber, TemplateType templateType, CancellationToken ct)
    {
        await using var customersDb = await dbFactory.CreateDbContextAsync(ct);
        await using var templatesDb = await dbFactory.CreateDbContextAsync(ct);

        // NOTE: overhead for two unique-index select. just example of parallel execution and limitation of EF core
        var customerTask = customersDb.Customers.AsNoTracking().SingleOrDefaultAsync(c => c.CreditNumber == creditNumber, ct);
        var templateTask = templatesDb.Templates.AsNoTracking().SingleOrDefaultAsync(t => t.Type == templateType, ct);

        await Task.WhenAll(customerTask, templateTask);

        var (customer, template) = (await customerTask, await templateTask);

        if (customer is null)
        {
            return Errors.Customer.NotFound(creditNumber);
        }
        if (template is null)
        {
            return Errors.Template.NotFound(templateType);
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        // NOTE: We can store in-memory Dictionary<CustomerId, CreditNumber> and reverse version.
        // For example fast validation or execute that query parallel with tow above
        if (await WasSentRecentlyAsync(customer.Id, templateType, now, ct))
        {
            return Errors.Sms.AlreadySent(templateType, options.Value.DuplicateWindow);
        }

        var body = renderer.Render(template.Body, customer);
        if (body.IsError)
        {
            return body.Errors;
        }

        var message = new SmsMessage
        {
            CustomerId = customer.Id,
            TemplateType = templateType,
            Recipient = customer.PhoneNr,
            Body = body.Value,
            Status = SmsStatus.Pending,
            TraceParent = Activity.Current?.Id,
            CreatedAtUtc = now,
        };

        db.SmsMessages.Add(message);
        await db.SaveChangesAsync(ct);

        try
        {
            var result = await smsSender.SendAsync(new SmsRequest(message.Recipient, message.Body, Reference: message.Id.ToString()), ct);

            message.Status = SmsStatus.Sent;
            message.ProviderMessageId = result.ProviderMessageId;
            message.ProviderStatus = result.ProviderStatus;
            message.SentAtUtc = timeProvider.GetUtcNow().UtcDateTime;
        }
        catch (SmsProviderException ex)
        {
            logger.LogWarning(ex, "Sending SMS {MessageId} to customer {CreditNumber} failed", message.Id, creditNumber);
            message.Status = ex.MayHaveBeenSent ? SmsStatus.Unknown : SmsStatus.Failed;
            message.Error = ex.Message;
        }

        await db.SaveChangesAsync(CancellationToken.None);
        return message;
    }

    // NOTE: transitions are monotonic and skips allowed; no need a full state machine
    public async Task ApplyStatusReportAsync(SmsStatusReport report, CancellationToken ct)
    {
        var message = int.TryParse(report.Reference, out var id) ? await db.SmsMessages.FindAsync([id], ct) : null;
        if (message is null || (message.ProviderMessageId is not null && message.ProviderMessageId != report.ProviderMessageId))
        {
            logger.LogWarning("Status report {ProviderMessageId} with reference {Reference} matches no message",
                report.ProviderMessageId, report.Reference);
            return;
        }

        if (IsFinal(message.Status))
        {
            return;
        }

        var at = report.StatusAt.UtcDateTime;
        if (message.ProviderStatusAtUtc is { } last && at < last)
        {
            return;
        }

        message.ProviderMessageId ??= report.ProviderMessageId;
        message.SentAtUtc ??= at;
        message.Status = report.Status;
        message.ProviderStatus = report.ProviderStatus;
        message.ProviderStatusReason = report.ProviderStatusReason;
        message.ProviderStatusAtUtc = at;

        await db.SaveChangesAsync(ct);
    }

    private static bool IsFinal(SmsStatus status) => status is SmsStatus.Delivered or SmsStatus.Undelivered;

    private Task<bool> WasSentRecentlyAsync(int customerId, TemplateType templateType, DateTime now, CancellationToken ct)
    {
        var since = now - options.Value.DuplicateWindow;

        return db.SmsMessages.AnyAsync(
            m => m.CustomerId == customerId
                 && m.TemplateType == templateType
                 && m.Status != SmsStatus.Failed
                 && m.Status != SmsStatus.Undelivered
                 && m.CreatedAtUtc >= since,
            ct);
    }
}
