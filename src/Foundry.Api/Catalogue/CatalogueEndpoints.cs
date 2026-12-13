using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The catalogue of the portal (FR-101, FR-102, NFR-03): <c>GET /api/portal/catalogue?scope=all|mine|common&amp;protocol=&amp;state=divergences</c>,
/// signed in, no team space asked. <c>scope</c> is « Toutes » (<c>all</c>, the default), « Mes API » (<c>mine</c>: every
/// team of the caller's identity, never the administrators' group) or « Communes » (<c>common</c>); any other value is a
/// bare 400. <c>protocol</c> keeps the APIs served with it; none, every protocol. <c>state</c> keeps the APIs in that
/// state: <c>divergences</c>, « avec écarts », the APIs with at least one contract / traffic divergence not accepted
/// (EP-001-S10); none, every state; any other value is a bare 400. It reads what the last pass of the
/// projection kept, never Microcks. <c>GET /api/portal/apis/{name}/changes</c>, signed in, no team space asked: the
/// « Changements » page of an API, its versions proposed before their merge compared with the version in force (FR-301).
/// </summary>
internal static class CatalogueEndpoints
{
    public static RouteGroupBuilder MapCatalogue(this RouteGroupBuilder api)
    {
        api.MapGet("/portal/catalogue", (string? scope, string? protocol, string? state, HttpContext context, CallerTeamSpace caller, ReadCatalogueUseCase read) =>
            CatalogueView.Of(read.Handle(new ReadCatalogueQuery(new CatalogueFilter(ScopeOf(scope, () => caller.TeamsOf(context.User)), ProtocolOf(protocol)), StateOf(state)))));
        // EP-003-S02: the « Changements » page of an API, as the last pass kept it (FR-301, NFR-03).
        api.MapGet("/portal/apis/{name}/changes", (string name, ReadApiChangesUseCase read) =>
            ApiChangesView.Of(read.Handle(new ReadApiChangesQuery(new ApiName(name)))));
        return api;
    }

    /// <summary>The scope the request names, <c>all</c> when it names none; the teams of the caller read only for <c>mine</c>.</summary>
    private static CatalogueScope ScopeOf(string? scope, Func<IReadOnlyList<TeamSpaceId>> teams) => scope switch
    {
        null or "" or "all" => CatalogueScope.All,
        "mine" => CatalogueScope.Mine(teams()),
        "common" => CatalogueScope.Common,
        _ => throw new MalformedRequestException("scope is all, mine or common"),
    };

    /// <summary>The state the request names, none for every state when it names none.</summary>
    private static ApiState? StateOf(string? state) => state switch
    {
        null or "" => null,
        "divergences" => ApiState.WithDivergences,
        _ => throw new MalformedRequestException("state is divergences"),
    };

    private static ApiProtocol? ProtocolOf(string? protocol) => string.IsNullOrWhiteSpace(protocol) ? null : new ApiProtocol(protocol);
}
