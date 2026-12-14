using Foundry.Application.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// Proposal's <see cref="IMergeSources"/>: reads the team's rule, the owner and the reach of the base repository, and the
/// delivery gate's rejection filter, checks and writer, from their own ports. Owns no rule: it decides nothing.
/// </summary>
internal sealed class MergeSourcesReader(ITeamAcceptanceRules rules, IDeliverySources deliveries, ITeamRepositoryReads reads,
    IRepositoryOwners owners) : IMergeSources
{
    public bool AllowsMerge(TeamSpaceId teamSpace) => rules.Of(teamSpace).AllowsMerge();

    public ApiOwner OwnerOf(RepositoryName repository) => owners.OwnerOf(repository);

    public bool Reaches(TeamSpaceId teamSpace, RepositoryName repository) =>
        reads.SettingsOf(teamSpace).Reaches(repository, () => reads.BoundTo(teamSpace));

    public IRejectionFilter Filter => deliveries.Filter;

    public IDeliveryChecks Checks => deliveries.Checks;

    public IPullRequestWriter Writer(TeamSpaceId teamSpace) => deliveries.Writer(teamSpace);

    public async ValueTask<bool> AllowsMergeAsync(TeamSpaceId teamSpace, CancellationToken cancellationToken) =>
        (await rules.OfAsync(teamSpace, cancellationToken)).AllowsMerge();

    public ValueTask<ApiOwner> OwnerOfAsync(RepositoryName repository, CancellationToken cancellationToken) =>
        owners.OwnerOfAsync(repository, cancellationToken);

    public async ValueTask<bool> ReachesAsync(TeamSpaceId teamSpace, RepositoryName repository, CancellationToken cancellationToken) =>
        (await reads.SettingsOfAsync(teamSpace, cancellationToken)).Reaches(repository, () => reads.BoundTo(teamSpace));

    public ValueTask<IPullRequestWriter> WriterAsync(TeamSpaceId teamSpace, CancellationToken cancellationToken) =>
        deliveries.WriterAsync(teamSpace, cancellationToken);

    public ValueTask<CheckReport> CheckAsync(DeliveryCandidate candidate, CancellationToken cancellationToken) =>
        deliveries.CheckAsync(candidate, cancellationToken);
}
