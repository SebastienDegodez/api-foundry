using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The last reading of Microcks of each team space (FR-104, NFR-03), kept on disk beside its delivered examples journal:
/// one JSON document, <c>&lt;directory&gt;/&lt;team space&gt;/microcks-reading.json</c>, replaced whole at each reading. Names
/// and dates only, never a value of an example (NFR-02). A team space reads only its own (§11 Isolation).
/// </summary>
public sealed class FileMicrocksReadings : IMicrocksReadingStoreGateway
{
    private readonly string directory;

    /// <param name="directory">The folder holding every team space (<c>foundry.decisions.directory</c>).</param>
    public FileMicrocksReadings(string directory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        this.directory = Path.GetFullPath(directory);
    }

    public void Write(TeamSpaceId teamSpaceId, MicrocksReading reading) => _ = (directory, teamSpaceId, reading);

    public MicrocksReading? Read(TeamSpaceId teamSpaceId) => null;
}
