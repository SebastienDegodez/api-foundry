namespace Foundry.Api.Shared;

/// <summary>
/// An address whose answer depends on who reads it, and on their language: no cache on the way keeps it (<c>Cache-Control: no-store</c>), so that
/// none hands one reader what it kept of another. Nothing being kept, no <c>Vary</c> is needed.
/// </summary>
internal static class Unkept
{
    public static RouteHandlerBuilder KeptByNoCache(this RouteHandlerBuilder route) => route.AddEndpointFilter(async (context, next) =>
    {
        context.HttpContext.Response.Headers.CacheControl = "no-store";
        return await next(context);
    });
}
