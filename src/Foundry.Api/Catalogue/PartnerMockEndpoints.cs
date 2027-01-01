using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The mocks of the partner companies (FR-604). On the « Partenaires » tab of an API, for an internal person, how the mock of each
/// company stands (<c>GET /api/portal/apis/{name}/partner-mocks</c>), derived at each reading; an API the caller does not see is a
/// 404. In the Administration, for an administrator only (<c>NotAnAdministrator</c>, 403, the use cases checking it too), the
/// sandbox repository of the instance and how its workflow stands (<c>GET /api/admin/sandbox-repository</c>), and its declaration
/// (<c>PUT /api/admin/sandbox-repository</c>, answered with it), refused with <c>SandboxForgeNotServed</c>,
/// <c>SandboxRepositoryNotReachable</c>, <c>SandboxRightMissing</c>, <c>SandboxRepositoryNotDedicated</c> (422) and
/// <c>SandboxForgeUnavailable</c> (503). Translates the request into the domain's values; the rules live in the use cases.
/// </summary>
internal static class PartnerMockEndpoints
{
    public static RouteGroupBuilder MapPartnerMocks(this RouteGroupBuilder api)
    {
        api.MapGet("/portal/apis/{name}/partner-mocks", async (string name, Paging paging, ReadPartnerMocksUseCase read, CancellationToken cancellationToken) =>
            paging.Of(PartnerMocksView.Of(await read.HandleAsync(new ReadPartnerMocksQuery(new ApiName(name)), cancellationToken)), answer => answer.Mocks, (answer, rows) => answer with { Mocks = rows })).OfAnApiSeen();
        var administration = api.MapAdministration();
        administration.MapGet("/sandbox-repository", async (ReadSandboxRepositoryUseCase read, CancellationToken cancellationToken) =>
            await read.HandleAsync(new ReadSandboxRepositoryQuery(), cancellationToken));
        // The answer is a read after the write.
        administration.MapPut("/sandbox-repository", async (HttpContext context, SandboxRepositoryGift? gift, DeclareSandboxRepositoryUseCase declare,
            ReadSandboxRepositoryUseCase read, IHostApplicationLifetime lifetime) =>
        {
            var repository = new RepositoryName(Forge.Named(gift?.Forge ?? Forge.GitHub.Identifier), MalformedRequestException.Required(gift?.Repository, "repository"));
            await declare.HandleAsync(new DeclareSandboxRepositoryCommand(
                new SandboxDeclarationId(Guid.NewGuid()), repository, new PartnerDecider(CallerName.Of(context).Name)), lifetime.ApplicationStopping);
            return await read.HandleAsync(new ReadSandboxRepositoryQuery(), context.RequestAborted);
        });
        return api;
    }
}

/// <summary>The mocks of the partners of an API as the tab reads them.</summary>
internal sealed record PartnerMocksView(string Api, bool MicrocksRead, IReadOnlyList<PartnerMockViewModel> Mocks)
{
    internal static PartnerMocksView Of(PartnerMocksViewModel read) => new(read.Api.Value, read.MicrocksRead, read.Mocks);
}

/// <summary>The repository an administrator declares: its forge (<c>github</c> when none) and its name on it (<c>owner/name</c>).</summary>
internal sealed record SandboxRepositoryGift(string? Forge, string? Repository);
