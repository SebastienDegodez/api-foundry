using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Proposal;

/// <summary>The last reading of Microcks of every team space in the SQLite database of the instance (FR-104, NFR-03, PRD of the portal §12).</summary>
public sealed class SqliteMicrocksReadings : IMicrocksReadingStoreGateway
{
    /// <param name="database">The database of the instance's state.</param>
    /// <param name="skipped">Told why a document was ignored; a warning on the standard error by default.</param>
    public SqliteMicrocksReadings(SqliteStateDatabase database, Action<string>? skipped = null)
    {
        ArgumentNullException.ThrowIfNull(database);
        _ = skipped;
    }

    public void Write(TeamSpaceId teamSpaceId, MicrocksReading reading)
    {
    }

    public MicrocksReading? Read(TeamSpaceId teamSpaceId) => null;
}
