using System.Diagnostics;

namespace Greenhouse;

/// <summary>
/// Writes the bodies and content types of each exchange on its server span, after OpenTelemetry's semantic
/// conventions (<c>http.request.body.content</c>, <c>http.response.body.content</c>,
/// <c>http.request.header.content-type</c>, <c>http.response.header.content-type</c>): ASP.NET Core's instrumentation
/// records neither. API Foundry compares these bodies with the contract. Demo data only: a real service masks what it sends.
/// </summary>
public sealed class BodyCapture(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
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
