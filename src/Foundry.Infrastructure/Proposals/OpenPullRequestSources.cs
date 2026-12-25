using Foundry.Application.Proposal;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// Proposal's <see cref="IOpenPullRequestSources"/>: forwards each read to the reach reads of Team context, the owners of
/// the repositories, the APIs assigned and the sources of the delivery. It decides nothing.
/// </summary>
internal sealed class OpenPullRequestSources(IProposalRepositoryReads reads, IRepositoryOwners owners, IDeliverySources deliveries, ITeamSpaceAssignments assignments)
    : IOpenPullRequestSources
{
    public ValueTask<AllowedRepositories> SettingsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        reads.SettingsOfAsync(teamSpaceId, cancellationToken);

    public ValueTask<BoundRepositories> BoundToAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => reads.BoundToAsync(teamSpaceId, cancellationToken);

    public ValueTask<ApiOwner> OwnerOfAsync(RepositoryName repository, CancellationToken cancellationToken) =>
        owners.OwnerOfAsync(repository, cancellationToken);

    public ValueTask<AssignedApis> AssignedAsync(CancellationToken cancellationToken) => assignments.AssignedAsync(cancellationToken);

    public IRejectionFilter Filter => deliveries.Filter;

    public ValueTask<IPullRequestWriter> WriterAsync(TeamSpaceId teamSpace, CancellationToken cancellationToken) =>
        deliveries.WriterAsync(teamSpace, cancellationToken);

    public ValueTask<CheckReport> CheckAsync(DeliveryCandidate candidate, CancellationToken cancellationToken) =>
        deliveries.CheckAsync(candidate, cancellationToken);
}
