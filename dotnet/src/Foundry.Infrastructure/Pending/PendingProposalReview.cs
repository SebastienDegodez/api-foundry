using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Pending;

/// <summary>
/// Stands for the proposal store and the schema conformance of an edited value (EP-014-S04, Java's proposal persistence
/// and <c>ContractValueConformance</c>) until they are composed on this host. Fails closed: every call is
/// <see cref="AdapterNotPortedException"/> (501). Registered with <c>TryAdd</c>: the real adapters, once composed first,
/// take its place.
/// </summary>
public sealed class PendingProposalReview : IProposalRepository, IValueConformance
{
    public Proposal? Find(ProposalId id, TeamSpaceId teamSpaceId) => throw NotPorted();

    public void Save(Proposal proposal) => throw NotPorted();

    public IReadOnlyList<Proposal> AllIn(TeamSpaceId teamSpaceId) => throw NotPorted();

    public ConformanceFindings Judge(ProposedDelivery delivery, ReviewItemKey key, ValueEdit edit) => throw NotPorted();

    private static AdapterNotPortedException NotPorted() => new("proposal store");
}
