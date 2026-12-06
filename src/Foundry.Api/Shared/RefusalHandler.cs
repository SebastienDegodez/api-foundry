using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;
using Foundry.Infrastructure.Pending;

namespace Foundry.Api.Shared;

/// <summary>
/// Answers a refusal of the core or of the entry point with its status and its <see cref="Refusal"/> JSON, in the
/// request's language (<see cref="Refusals"/>), a request the entry point cannot read with a bare 400, a request the host
/// cannot read (<see cref="BadHttpRequestException"/>, such as a body past its limit) with its own status and no body, a
/// placeholder adapter reached with a bare 501; any other exception is left to the host.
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

        if (exception is MalformedRequestException)
        {
            httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
            return true;
        }

        if (exception is AdapterNotPortedException)
        {
            httpContext.Response.StatusCode = StatusCodes.Status501NotImplemented;
            return true;
        }

        if (Refusals.Of(exception, RequestLanguage.Of(httpContext.Request)) is not { } answer)
        {
            return false;
        }

        httpContext.Response.StatusCode = answer.Status;
        if (answer.RetryAfterSeconds is { } seconds)
        {
            httpContext.Response.Headers.RetryAfter = seconds.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        await httpContext.Response.WriteAsJsonAsync(answer.Refusal, json.Value.SerializerOptions.GetTypeInfo(typeof(Refusal)), "application/json", cancellationToken);
        return true;
    }
}
