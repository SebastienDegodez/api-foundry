using Foundry.Domain.Design;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// The counts of each replica kept as files in the directory shared by the replicas (<c>foundry.decisions.directory</c>):
/// <c>&lt;team space&gt;/traffic-counts/&lt;replica&gt;.json</c>, one per replica and per start, written beside then moved
/// in place, never written again without a change (FR-102, FR-103, NFR-02).
/// </summary>
/// <param name="directory">The folder shared by the replicas (<c>foundry.decisions.directory</c>).</param>
public sealed class FileReplicaTrafficCounts(string directory) : IReplicaTrafficCountsRepository
{
    private readonly string directory = directory;
}
