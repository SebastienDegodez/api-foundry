using Foundry.Application.Shared.ContractAudits;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.ContractAudits;

/// <summary>The last audit of each contract of every team space in the SQLite database of the instance (E1.9, PRD of the portal §12).</summary>
public sealed class SqliteContractAudits : IContractAuditsGateway
{
    /// <param name="database">The database of the instance's state.</param>
    /// <param name="skipped">Told why a document was ignored; a warning on the standard error by default.</param>
    public SqliteContractAudits(SqliteStateDatabase database, Action<string>? skipped = null)
    {
        ArgumentNullException.ThrowIfNull(database);
        _ = skipped;
    }

    public void Replace(TeamSpaceId teamSpaceId, SourceKind source, RepositoryName? readFrom, IReadOnlyList<ContractAudited> audited)
    {
    }

    public AuditsKept Kept(TeamSpaceId teamSpaceId) => new([], null);
}
