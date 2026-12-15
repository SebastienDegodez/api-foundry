using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.TeamSpace;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Proposals;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// The repository reads of a team as each context holds them: Team context's own, and the ports of Test design and Proposal
/// served through the published query and their adapters, over the same two sources.
/// </summary>
internal sealed class RepositoryReads(ITeamRepositoryReads reads) : ITeamRepositoryReads, IDesignRepositoryReads, IProposalRepositoryReads
{
    private readonly DesignRepositoryReads design = new(new TeamSpaceRepositoryReads(reads));
    private readonly ProposalRepositoryReads proposal = new(new TeamSpaceRepositoryReads(reads));

    public ValueTask<AllowedRepositories> SettingsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        reads.SettingsOfAsync(teamSpaceId, cancellationToken);

    public BoundRepositories BoundTo(TeamSpaceId teamSpaceId) => reads.BoundTo(teamSpaceId);

    ValueTask<AllowedRepositories> IDesignRepositoryReads.SettingsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        design.SettingsOfAsync(teamSpaceId, cancellationToken);

    BoundRepositories IDesignRepositoryReads.BoundTo(TeamSpaceId teamSpaceId) => design.BoundTo(teamSpaceId);

    ValueTask<AllowedRepositories> IProposalRepositoryReads.SettingsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        proposal.SettingsOfAsync(teamSpaceId, cancellationToken);

    BoundRepositories IProposalRepositoryReads.BoundTo(TeamSpaceId teamSpaceId) => proposal.BoundTo(teamSpaceId);
}
