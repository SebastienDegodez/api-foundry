using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// Everything the counts of a replica hold, told to whoever keeps them: the counts answer through these calls instead of
/// exposing their state, and miss nothing <see cref="ReplicaTrafficCounts.Recall"/> needs to rebuild them. The calls come
/// in this order: identity, period, then each API and hour with its counts.
/// </summary>
/// <remarks>Kept in Domain, as <c>IProposedContractRecording</c>: Domain cannot reference Application.</remarks>
public interface IReplicaTrafficCountsRecording
{
    void Identity(TeamSpaceId teamSpaceId, ReplicaId replica);

    void Period(CountedPeriod period);

    /// <summary>Where the counts of that API in that hour are told.</summary>
    ITrafficCountsRecording Hour(ApiHour hour);
}
