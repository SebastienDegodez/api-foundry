using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;

namespace Foundry.Api.Shared;

/// <summary>
/// Answers a refusal of the core or of the entry point with its status and its <see cref="Refusal"/> JSON, in the
/// request's language (<see cref="Refusals"/>); any other exception is left to the host.
/// </summary>
internal sealed class RefusalHandler(IOptions<JsonOptions> json) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (Refusals.Of(exception, RequestLanguage.Of(httpContext.Request)) is not { } answer)
        {
            return false;
        }

        httpContext.Response.StatusCode = answer.Status;
        await httpContext.Response.WriteAsJsonAsync(answer.Refusal, json.Value.SerializerOptions.GetTypeInfo(typeof(Refusal)), "application/json", cancellationToken);
        return true;
    }
}
