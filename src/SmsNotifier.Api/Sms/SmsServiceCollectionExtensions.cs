using System.Net.Http.Headers;
using Microsoft.Extensions.Options;
using Polly;
using SmsNotifier.Api.Sms.MessageBird;

namespace SmsNotifier.Api.Sms;

public static class SmsServiceCollectionExtensions
{
    public static IServiceCollection AddSmsSender(this IServiceCollection services, IConfiguration configuration)
    {
        var provider = configuration["Sms:Provider"] ?? "Fake";

        services.AddOptions<MessageBirdOptions>().Bind(configuration.GetSection(MessageBirdOptions.SectionName));
        services.AddSingleton<MessageBirdSignature>();

        if (provider.Equals("MessageBird", StringComparison.OrdinalIgnoreCase))
        {
            services.AddOptions<MessageBirdOptions>()
                .Validate(o => !string.IsNullOrWhiteSpace(o.AccessKey), "Sms:MessageBird:AccessKey is required.")
                .ValidateOnStart();

            services.AddHttpClient<ISmsSender, MessageBirdSmsSender>((sp, client) =>
            {
                var options = sp.GetRequiredService<IOptionsMonitor<MessageBirdOptions>>().CurrentValue;
                client.BaseAddress = new Uri(options.BaseUrl);
                client.Timeout = options.Timeout;
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("AccessKey", options.AccessKey);
            })
            .AddResilienceHandler("messagebird", (pipeline, context) =>
            {
                var options = context.ServiceProvider.GetRequiredService<IOptionsMonitor<MessageBirdOptions>>().CurrentValue;
                pipeline.AddRetry(MessageBirdRetry.Options(options.RetryDelay));
            });
        }
        else if (provider.Equals("Fake", StringComparison.OrdinalIgnoreCase))
        {
            services.AddSingleton<ISmsSender, FakeSmsSender>();
        }
        else
        {
            throw new InvalidOperationException($"Unknown Sms:Provider '{provider}'. Use 'Fake' or 'MessageBird'.");
        }

        return services;
    }
}
