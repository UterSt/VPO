using System.Diagnostics;

namespace Wordition.API.Middleware;

/// <summary>Records operation outcomes without credentials, bodies or query parameters.</summary>
public sealed class RequestAuditMiddleware(RequestDelegate next, ILogger<RequestAuditMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var started = Stopwatch.GetTimestamp();
        await next(context);
        if (HttpMethods.IsGet(context.Request.Method) && context.Response.StatusCode < 400)
        {
            return;
        }

        logger.LogInformation(
            "HTTP operation {Method} {Path} status={StatusCode} elapsedMs={ElapsedMs:F1} traceId={TraceId}",
            context.Request.Method,
            context.Request.Path.Value,
            context.Response.StatusCode,
            Stopwatch.GetElapsedTime(started).TotalMilliseconds,
            context.TraceIdentifier);
    }
}
