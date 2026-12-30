using Foundry.Api.Shared;
using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The guides the team that owns an API wrote for it (PRD of the portal, §12), signed in, no team space asked, as the last pass of the
/// catalogue read them: <c>GET /api/portal/apis/{name}/guides</c>, their list, and <c>GET /api/portal/apis/{name}/guides/{guide}/text</c>, one of them
/// by its file or its title, its Markdown as written. That address ends with a segment of its own: API Foundry MCP puts the name of an API in an address
/// without escaping its « / », and no name may make <c>guides.md</c> read as the name of a guide, whose text would reach the agent unannounced. For an agent, <c>GET /api/portal/apis/{name}/guides.md</c> writes the list in Markdown and, with
/// <c>?title=</c>, the guide of that title or of that file, both in the language of the request; a blank title asks for the list. An API the user does not see is an unknown one (404), one no team owns is refused (403).
/// </summary>
internal static class ApiGuideEndpoints
{
    public static RouteGroupBuilder MapApiGuides(this RouteGroupBuilder api)
    {
        api.MapGet("/portal/apis/{name}/guides", async (string name, ReadApiGuidesUseCase read, CancellationToken cancellationToken) =>
            ApiGuidesView.Of(await read.HandleAsync(new ReadApiGuidesQuery(new ApiName(name)), cancellationToken)));
        api.MapGet("/portal/apis/{name}/guides/{guide}/text", async (string name, string guide, ReadApiGuideUseCase read, CancellationToken cancellationToken) =>
            ApiGuideView.Of(await read.HandleAsync(new ReadApiGuideQuery(new ApiName(name), guide), cancellationToken)));
        api.MapGet("/portal/apis/{name}/guides.md", async (string name, string? title, HttpRequest request, IServiceProvider services, CancellationToken cancellationToken) =>
            Results.Text(await ContextAsync(new ApiName(name), title, request, services, cancellationToken), "text/markdown; charset=utf-8")).KeptByNoCache();
        return api;
    }

    /// <summary>The guides of the API as an agent reads them, or the one it asks for.</summary>
    private static async Task<string> ContextAsync(ApiName api, string? title, HttpRequest request, IServiceProvider services, CancellationToken cancellationToken)
    {
        var language = RequestLanguage.Of(request);
        if (string.IsNullOrWhiteSpace(title))
        {
            var guides = await services.GetRequiredService<ReadApiGuidesUseCase>().HandleAsync(new ReadApiGuidesQuery(api), cancellationToken);
            return services.GetRequiredService<WriteGuidesContextUseCase>().Handle(new WriteGuidesContextQuery(api, guides, language));
        }

        var guide = await services.GetRequiredService<ReadApiGuideUseCase>().HandleAsync(new ReadApiGuideQuery(api, title), cancellationToken);
        return services.GetRequiredService<WriteGuideContextUseCase>().Handle(new WriteGuideContextQuery(api, guide, language));
    }
}
