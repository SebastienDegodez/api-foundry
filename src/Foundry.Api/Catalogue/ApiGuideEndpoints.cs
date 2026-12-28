using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The guides the team that owns an API wrote for it (PRD of the portal, §12), signed in, no team space asked, as the last pass of the
/// catalogue read them: <c>GET /api/portal/apis/{name}/guides</c>, their list, and <c>GET /api/portal/apis/{name}/guides/{guide}</c>, one of them
/// by the name of its file, its Markdown as written. An API the user does not see is an unknown one (404), one no team owns is refused (403).
/// </summary>
internal static class ApiGuideEndpoints
{
    public static RouteGroupBuilder MapApiGuides(this RouteGroupBuilder api)
    {
        api.MapGet("/portal/apis/{name}/guides", async (string name, ReadApiGuidesUseCase read, CancellationToken cancellationToken) =>
            ApiGuidesView.Of(await read.HandleAsync(new ReadApiGuidesQuery(new ApiName(name)), cancellationToken)));
        api.MapGet("/portal/apis/{name}/guides/{guide}", async (string name, string guide, ReadApiGuideUseCase read, CancellationToken cancellationToken) =>
            ApiGuideView.Of(await read.HandleAsync(new ReadApiGuideQuery(new ApiName(name), guide), cancellationToken)));
        return api;
    }
}
