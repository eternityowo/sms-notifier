using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using SmsNotifier.Api.Api;
using SmsNotifier.Api.Data;
using SmsNotifier.Api.Notifications;
using SmsNotifier.Api.Sms;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<BadRequestExceptionHandler>();
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddValidation();

builder.Services.AddPooledDbContextFactory<AppDbContext>((sp, options) =>
    options.UseSqlServer(sp.GetRequiredService<IConfiguration>().GetConnectionString("Default")));
builder.Services.AddScoped(sp => sp.GetRequiredService<IDbContextFactory<AppDbContext>>().CreateDbContext());

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<TemplateRenderer>();
builder.Services.Configure<NotificationOptions>(builder.Configuration.GetSection(NotificationOptions.SectionName));
builder.Services.AddScoped<NotificationService>();
builder.Services.AddSmsSender(builder.Configuration);

var app = builder.Build();

app.UseTraceIdHeader();
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

if (app.Configuration.GetValue("Database:MigrateOnStartup", true))
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
}

app.MapApiEndpoints();

app.Run();

public partial class Program;
