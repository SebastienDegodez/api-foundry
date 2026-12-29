namespace Foundry.Api.Security;

/// <summary>
/// What Foundry tells the browser with every request it handles (PRD-access A1.5), its refusals and the files of the web page included.
/// <c>Content-Security-Policy</c>: the page runs, loads and calls nothing but Foundry, so that a text someone typed never
/// runs as a script, even if a screen let it through; no other site shows it in a frame, where a person would click « Connecter » without seeing it.
/// <c>X-Content-Type-Options</c>: a file is read as the type it is served with, so that a contract or an answer never
/// passes for a script. The policy says nothing of forms (<c>form-action</c>): the sign-out is a form that Foundry redirects
/// to the identity provider, which a browser would refuse to follow. It holds for Foundry's own page only: inside Microcks,
/// the page is Microcks', and so is its policy.
/// </summary>
internal static class BrowserProtection
{
    private const string Policy = "default-src 'self'; object-src 'none'; base-uri 'none'; frame-ancestors 'none'";

    /// <summary>Written when the answer starts: the handler of the refusals clears the headers set before it.</summary>
    public static WebApplication UseBrowserProtection(this WebApplication app)
    {
        app.Use((context, next) =>
        {
            context.Response.OnStarting(() =>
            {
                context.Response.Headers.ContentSecurityPolicy = Policy;
                context.Response.Headers.XContentTypeOptions = "nosniff";
                return Task.CompletedTask;
            });
            return next(context);
        });
        return app;
    }
}
