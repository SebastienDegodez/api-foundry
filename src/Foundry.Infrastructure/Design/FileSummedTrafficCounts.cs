using Foundry.Application.Design;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// The sum of the counts of every replica kept as a file per team space in the directory shared by the replicas
/// (<c>foundry.decisions.directory</c>): <c>&lt;team space&gt;/traffic-counts.json</c>, written beside then moved in place
/// (FR-102, FR-103).
/// </summary>
/// <param name="directory">The folder shared by the replicas (<c>foundry.decisions.directory</c>).</param>
public sealed class FileSummedTrafficCounts(string directory) : ISummedTrafficCountsGateway
{
    private readonly string directory = directory;
}
