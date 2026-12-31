using Foundry.Application.Catalogue.Published;
using Foundry.Application.Proposal;
using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// The owners a proposal is taken further with, for the person who does: an API private to teams of which they are none is assigned to
/// nobody, since the refusal would name its team (A5.3, NFR-A02).
/// </summary>
internal sealed class OwnersKeepingPrivateApis(IRepositoryOwners owners, ITeamSpaceApis catalogue, IUserAuthorization user) : IRepositoryOwners
{
    public ValueTask<ApiOwner> OwnerOfAsync(RepositoryName repository, CancellationToken cancellationToken) => owners.OwnerOfAsync(repository, cancellationToken);

    public async ValueTask<AssignedApis> AssignedAsync(CancellationToken cancellationToken) =>
        (await owners.AssignedAsync(cancellationToken)).Without(await catalogue.PrivateToOthersAsync(user.TeamSpaces(), cancellationToken));
}
