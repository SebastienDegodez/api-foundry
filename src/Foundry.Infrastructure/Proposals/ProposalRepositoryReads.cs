using Foundry.Application.Proposal;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// Proposal's port <see cref="IProposalRepositoryReads"/> answered by Team context's published query
/// <see cref="ITeamSpaceRepositoryReads"/> (§11 Isolation): the reads are translated, nothing is decided.
/// </summary>
internal sealed class ProposalRepositoryReads(ITeamSpaceRepositoryReads reads) : IProposalRepositoryReads
{
    public async ValueTask<AllowedRepositories> SettingsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        new(await reads.NamedRepositoriesOfAsync(teamSpaceId, cancellationToken));

    public BoundRepositories BoundTo(TeamSpaceId teamSpaceId) =>
        new(reads.BoundScopesOf(teamSpaceId).Select(scope => new RepositoryScope(scope.Forge, scope.Pattern)));
}
