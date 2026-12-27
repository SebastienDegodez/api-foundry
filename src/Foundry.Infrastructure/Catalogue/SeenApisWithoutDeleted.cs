using Foundry.Application.Catalogue.Published;
using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>Whether a person sees an API, for the contexts that keep something of it (A2.9): nobody sees one deleted now, whereas <paramref name="seen"/> takes any API the catalogue does not hold for seen.</summary>
internal sealed class SeenApisWithoutDeleted(ISeenApis seen, IDeletedApis deletions) : ISeenApis
{
    public async Task<bool> SeesAsync(ApiName api, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken) =>
        !(await deletions.DeletedAsync(cancellationToken)).Contains(api) && await seen.SeesAsync(api, teams, cancellationToken);
}
