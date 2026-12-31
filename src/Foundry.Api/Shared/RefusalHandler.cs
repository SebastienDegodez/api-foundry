using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;

namespace Foundry.Api.Shared;

/// <summary>
/// Answers a refusal of the core or of the entry point with its status and its <see cref="Refusal"/> problem
/// (<c>application/problem+json</c>), in the request's language (<see cref="Refusals"/>), a request the entry point cannot read
/// (<see cref="MalformedRequestException"/>) or the host cannot (<see cref="BadHttpRequestException"/>) among them; any other exception is left to the host.
/// </summary>
internal sealed class RefusalHandler(IOptions<JsonOptions> json) : IExceptionHandler
{
    /// <summary>
    /// Says why the API refuses a body whose type of content no route of the address reads: the routing answers it, a status alone, before any
    /// of them runs.
    /// </summary>
    public static async Task SayOtherContentAsync(StatusCodeContext pages)
    {
        var context = pages.HttpContext;
        if (context.Response.StatusCode == StatusCodes.Status415UnsupportedMediaType && context.Request.Path.StartsWithSegments("/api"))
        {
            var json = context.RequestServices.GetRequiredService<IOptions<JsonOptions>>();
            await new RefusalHandler(json).TryHandleAsync(context, MultipartUpload.OtherContent(), context.RequestAborted);
        }
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (Refusals.Of(exception, RequestLanguage.Of(httpContext.Request)) is not { } answer)
        {
            return false;
        }

        httpContext.Response.StatusCode = answer.Status;
        if (answer.Status == StatusCodes.Status401Unauthorized)
        {
            // RFC 9110: the same challenge whatever refused the token, so that it tells no refusal from another.
            httpContext.Response.Headers.WWWAuthenticate = "Bearer";
        }

        if (answer.RetryAfterSeconds is { } seconds)
        {
            httpContext.Response.Headers.RetryAfter = seconds.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        await httpContext.Response.WriteAsJsonAsync(answer.Refusal, json.Value.SerializerOptions.GetTypeInfo(typeof(Refusal)), Refusal.MediaType, cancellationToken);
        return true;
    }
}
