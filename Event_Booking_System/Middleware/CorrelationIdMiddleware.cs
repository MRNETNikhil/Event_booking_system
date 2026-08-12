namespace Event_Booking_System.Middleware;

/// <summary>
/// Ensures every request carries a correlation id so logs across services can be
/// stitched together. Reads an inbound <c>X-Correlation-ID</c> header if the caller
/// (e.g. BookingService) supplies one, otherwise mints a new id. The id is pushed
/// into the logging scope (so every log line in the request carries it) and echoed
/// back on the response header.
///
/// This is deliberately in place from Phase 1 so it pairs cleanly with the
/// OpenTelemetry distributed tracing added in Phase 8.
/// </summary>
public class CorrelationIdMiddleware(RequestDelegate next, ILogger<CorrelationIdMiddleware> logger)
{
    public const string HeaderName = "X-Correlation-ID";

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = context.Request.Headers.TryGetValue(HeaderName, out var incoming)
                            && !string.IsNullOrWhiteSpace(incoming)
            ? incoming.ToString()
            : Guid.NewGuid().ToString();

        context.Items[HeaderName] = correlationId;

        // Echo it back before the body is written.
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = correlationId;
            return Task.CompletedTask;
        });

        using (logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = correlationId }))
        {
            await next(context);
        }
    }
}
