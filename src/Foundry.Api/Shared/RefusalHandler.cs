using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;

namespace Foundry.Api.Shared;

/// <summary>
/// Answers a refusal of the core or of the entry point with its status and its <see cref="Refusal"/> problem
/// (<c>application/problem+json</c>), in the request's language (<see cref="Refusals"/>), a request the entry point cannot read
/// (<see cref="MalformedRequestException"/>) among them; a request the host cannot read (<see cref="BadHttpRequestException"/>, such as a body past its limit) with its own status and no body; any
/// other exception is left to the host.
/// </summary>
internal sealed class RefusalHandler(IOptions<JsonOptions> json) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is BadHttpRequestException unreadable)
        {
            httpContext.Response.StatusCode = unreadable.StatusCode;
            return true;
        }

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
