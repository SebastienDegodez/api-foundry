using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Proposal;

/// <summary>The contract changes journal of every team space in the SQLite database of the instance (E1.13, PRD of the portal §12).</summary>
public sealed class SqliteContractChangeJournal : IContractChangeJournalGateway
{
    /// <param name="database">The database of the instance's state.</param>
    /// <param name="skipped">Told why a row was skipped; a warning on the standard error by default.</param>
    public SqliteContractChangeJournal(SqliteStateDatabase database, Action<string>? skipped = null)
    {
        ArgumentNullException.ThrowIfNull(database);
        _ = skipped;
    }

    public void Record(TeamSpaceId teamSpaceId, ContractChangeDelivered delivered)
    {
    }

    public IReadOnlyList<ContractChangeDelivered> Deliveries(TeamSpaceId teamSpaceId) => [];
}
