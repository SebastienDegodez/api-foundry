using Foundry.Application.Catalogue.Published;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// Proposal's <see cref="IMergeSources"/>: holds the instance's maximum age of a merge, and reads the team's rule, the owner and the reach of the base repository, the APIs assigned, those no team owns, and the
/// delivery gate's rejection filter, checks and writer, from their own ports. Owns no rule: it decides nothing.
/// </summary>
internal sealed class MergeSourcesReader(ITeamAcceptanceRules rules, IDeliverySources deliveries, IProposalRepositoryReads reads,
    IRepositoryOwners owners, IUnownedApis unowned, TimeSpan maximumAge) : IMergeSources
{
    public TimeSpan MaximumAge => maximumAge;

    public IRejectionFilter Filter => deliveries.Filter;

    public async ValueTask<bool> AllowsMergeAsync(TeamSpaceId teamSpace, CancellationToken cancellationToken) =>
        (await rules.OfAsync(teamSpace, cancellationToken)).AllowsMerge();

    public ValueTask<ApiOwner> OwnerOfAsync(RepositoryName repository, CancellationToken cancellationToken) =>
        owners.OwnerOfAsync(repository, cancellationToken);

    public ValueTask<AssignedApis> AssignedAsync(CancellationToken cancellationToken) => owners.AssignedAsync(cancellationToken);

    public Task<IReadOnlySet<ApiName>> UnownedAsync(CancellationToken cancellationToken) => unowned.UnownedAsync(cancellationToken);

    public async ValueTask<bool> ReachesAsync(TeamSpaceId teamSpace, RepositoryName repository, CancellationToken cancellationToken) =>
        (await reads.SettingsOfAsync(teamSpace, cancellationToken)).Reaches(repository, await reads.BoundToAsync(teamSpace, cancellationToken));

    public ValueTask<IPullRequestWriter> WriterAsync(TeamSpaceId teamSpace, CancellationToken cancellationToken) =>
        deliveries.WriterAsync(teamSpace, cancellationToken);

    public ValueTask<CheckReport> CheckAsync(DeliveryCandidate candidate, CancellationToken cancellationToken) =>
        deliveries.CheckAsync(candidate, cancellationToken);
}
