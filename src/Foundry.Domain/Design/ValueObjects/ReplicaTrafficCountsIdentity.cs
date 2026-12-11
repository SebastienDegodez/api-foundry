using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>Who the counts of a replica belong to: the team space and the replica that counted (FR-102, §11 Isolation).</summary>
internal sealed record ReplicaTrafficCountsIdentity(TeamSpaceId TeamSpaceId, ReplicaId Replica)
{
    internal void RecordTo(IReplicaTrafficCountsRecording recording) => recording.Identity(TeamSpaceId, Replica);
}
