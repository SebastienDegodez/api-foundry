using Microsoft.Extensions.FileProviders;

namespace Foundry.Api;

/// <summary>
/// The stand-alone web page, served by Foundry itself (PRD-access A1.5): the files of the built page
/// (<c>npm run build</c> in <c>webui/</c>) in the folder <c>FOUNDRY_WEBUI_DIRECTORY</c> names, <c>/</c> answering its
/// <c>index.html</c>. Same origin as the API, so the session cookie signs its calls in. The files need no sign-in: the
/// page asks who is signed in, then sends the person to sign in. A missing folder stops the start, naming the setting.
/// The page routes by its hash (<c>#generate</c>), so no other path falls back to it, but <c>/connect-agent</c>: API Foundry MCP
/// sends the browser of a person there with its request in the query (A6.5), and no hash can carry one. Without the setting, no page.
/// </summary>
internal static class WebPage
{
    private const string Setting = "FOUNDRY_WEBUI_DIRECTORY";

    public static WebApplication UseFoundryWebPage(this WebApplication app)
    {
        if (app.Configuration[Setting] is not { Length: > 0 } directory)
        {
            return app;
        }

        if (!Directory.Exists(directory) || !File.Exists(Path.Combine(directory, "index.html")))
        {
            throw new ArgumentException($"{Setting}: {directory} holds no built web page (index.html)", nameof(app));
        }

        var files = new PhysicalFileProvider(Path.GetFullPath(directory));
        app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = files });
        app.UseStaticFiles(new StaticFileOptions { FileProvider = files });
        app.MapGet("/connect-agent", (HttpRequest request) => Results.LocalRedirect($"/{request.QueryString}#connect-agent")).AllowAnonymous();
        return app;
    }
}
