namespace Foundry.Domain.Design;

/// <summary>
/// Repository of the traffic counts of each replica (FR-102, FR-103, NFR-02): one document per replica and per start, per
/// team space, on the shared volume, holding counts only, never a value. Its members come with the counts they keep.
/// </summary>
public interface IReplicaTrafficCountsRepository;
