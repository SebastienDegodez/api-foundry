using System.Diagnostics;

namespace Underwriting;

/// <summary>
/// Writes on each server span what API Foundry reads, after OpenTelemetry's semantic conventions: the bodies
/// (<c>http.request.body.content</c>, <c>http.response.body.content</c>), their content types and the business
/// correlation header <c>x-correlation-id</c> (<c>http.request.header.x-correlation-id</c>), which the advisor's page
/// sends on every call of one case. ASP.NET Core's instrumentation records none of them. Demo data only: a real service
/// masks what it sends.
/// </summary>
public sealed class ExchangeCapture(RequestDelegate next)
{
    private const string Correlation = "x-correlation-id";

    public async Task InvokeAsync(HttpContext context)
    {
        var correlation = context.Request.Headers[Correlation].ToString();
        if (Activity.Current is not { } span)
        {
            await next(context);
            return;
        }

        context.Request.EnableBuffering();
        var request = await new StreamReader(context.Request.Body, leaveOpen: true).ReadToEndAsync();
        context.Request.Body.Position = 0;

        var original = context.Response.Body;
        using var response = new MemoryStream();
        context.Response.Body = response;
        try
        {
            await next(context);
        }
        finally
        {
            response.Position = 0;
            Tag(span, "http.response.body.content", await new StreamReader(response).ReadToEndAsync());
            response.Position = 0;
            await response.CopyToAsync(original);
            context.Response.Body = original;
            Tag(span, "http.request.body.content", request);
            Tag(span, "http.request.header.content-type", context.Request.ContentType);
            Tag(span, "http.response.header.content-type", context.Response.ContentType);
            Tag(span, $"http.request.header.{Correlation}", correlation);
        }
    }

    private static void Tag(Activity span, string name, string? value)
    {
        if (!string.IsNullOrEmpty(value))
        {
            span.SetTag(name, value);
        }
    }
}
