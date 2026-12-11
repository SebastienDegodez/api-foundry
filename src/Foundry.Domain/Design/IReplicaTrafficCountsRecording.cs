namespace Foundry.Domain.Design;

/// <summary>
/// Everything the counts of a replica hold, told to whoever keeps them: the counts answer through these calls instead of
/// exposing their state, and miss nothing <see cref="ReplicaTrafficCounts.Recall"/> needs to rebuild them. The replica
/// comes first, then each API and hour with its counts.
/// </summary>
/// <remarks>Kept in Domain, as <c>IProposedContractRecording</c>: Domain cannot reference Application.</remarks>
public interface IReplicaTrafficCountsRecording
{
    void Replica(ReplicaId replica, CountedPeriod period);

    void Slice(ApiSlice slice, OperationCounts counts);
}
