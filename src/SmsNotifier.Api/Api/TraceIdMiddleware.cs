using System.Diagnostics;

namespace SmsNotifier.Api.Api;

public static class TraceIdMiddleware
{
    public const string HeaderName = "X-Trace-Id";

    public static IApplicationBuilder UseTraceIdHeader(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            var traceId = Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier;
            context.Response.OnStarting(() =>
            {
                context.Response.Headers[HeaderName] = traceId;
                return Task.CompletedTask;
            });

            await next(context);
        });
}
