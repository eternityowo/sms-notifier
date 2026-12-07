using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using SmsNotifier.Api.Data;
using SmsNotifier.Api.Domain;
using SmsNotifier.Api.Notifications;
using SmsNotifier.Api.Sms.MessageBird;

namespace SmsNotifier.Api.Api;

public static class Endpoints
{
    public static void MapApiEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api");

        api.MapPost("/notifications/sms", SendSms)
            .WithSummary("Send an SMS to a customer using one of the templates");

        api.MapGet("/customers", GetCustomers);
        api.MapGet("/customers/{creditNumber}/messages", GetCustomerMessages)
            .WithSummary("History of SMS sent to a customer, newest first");

        api.MapGet("/templates", GetTemplates);
        api.MapPut("/templates/{type}", UpdateTemplate)
            .WithSummary("Change the text of a template");

        api.MapGet("/webhooks/messagebird/status", HandleMessageBirdStatusReport)
            .WithSummary("Delivery status reports from MessageBird");
    }

    private static async Task<Results<Ok, UnauthorizedHttpResult, BadRequest>> HandleMessageBirdStatusReport(
        HttpRequest request, MessageBirdSignature signature, NotificationService service, CancellationToken cancellationToken)
    {
        if (!signature.IsValid(request.Headers[MessageBirdSignature.HeaderName], request.GetEncodedUrl(), []))
        {
            return TypedResults.Unauthorized();
        }

        var report = MessageBirdStatusReport.Parse(request.Query);
        if (report is null)
        {
            return TypedResults.BadRequest();
        }

        await service.ApplyStatusReportAsync(report, cancellationToken);
        return TypedResults.Ok();
    }

    private static async Task<Results<Created<SmsMessageDto>, Accepted<SmsMessageDto>, JsonHttpResult<SmsMessageDto>, ProblemHttpResult>> SendSms(
        SendSmsRequest request, NotificationService service, CancellationToken cancellationToken)
    {
        var creditNumber = request.CreditNumber;
        var result = await service.SendSmsAsync(creditNumber, request.Template, cancellationToken);
        if (result.IsError)
        {
            return result.Errors.ToProblem();
        }

        var message = result.Value;
        var dto = SmsMessageDto.From(message, creditNumber);

        //  NOTE: Better use outbox and background worker
        var location = $"/api/customers/{creditNumber}/messages";
        return message.Status switch
        {
            SmsStatus.Failed => TypedResults.Json(dto, statusCode: StatusCodes.Status502BadGateway),
            SmsStatus.Unknown => TypedResults.Accepted(location, dto),
            _ => TypedResults.Created(location, dto),
        };
    }

    private static async Task<List<CustomerDto>> GetCustomers(AppDbContext db, CancellationToken cancellationToken) =>
        await db.Customers
            .OrderBy(c => c.CreditNumber)
            .Select(c => new CustomerDto(c.CreditNumber, c.Name, c.PhoneNr.Value, c.Amount, c.DueDate))
            .ToListAsync(cancellationToken);

    private static async Task<Results<Ok<List<SmsMessageDto>>, ProblemHttpResult>> GetCustomerMessages(
        string creditNumber, AppDbContext db, CancellationToken cancellationToken)
    {
        var customer = await db.Customers
            .Include(c => c.Messages)
            .SingleOrDefaultAsync(c => c.CreditNumber == creditNumber, cancellationToken);

        if (customer is null)
        {
            return Errors.Customer.NotFound(creditNumber).ToProblem();
        }

        var messages = customer.Messages
            .OrderByDescending(m => m.Id)
            .Select(m => SmsMessageDto.From(m, creditNumber))
            .ToList();

        return TypedResults.Ok(messages);
    }

    private static async Task<List<TemplateDto>> GetTemplates(AppDbContext db, CancellationToken cancellationToken) =>
        await db.Templates
            .OrderBy(t => t.Id)
            .Select(t => new TemplateDto(t.Type, t.Body))
            .ToListAsync(cancellationToken);

    private static async Task<Results<Ok<TemplateDto>, ProblemHttpResult>> UpdateTemplate(
        TemplateType type, UpdateTemplateRequest request, AppDbContext db, CancellationToken cancellationToken)
    {
        var template = await db.Templates.SingleOrDefaultAsync(t => t.Type == type, cancellationToken);
        if (template is null)
        {
            return Errors.Template.NotFound(type).ToProblem();
        }

        template.Body = request.Body;
        await db.SaveChangesAsync(cancellationToken);
        return TypedResults.Ok(new TemplateDto(template.Type, template.Body));
    }
}
