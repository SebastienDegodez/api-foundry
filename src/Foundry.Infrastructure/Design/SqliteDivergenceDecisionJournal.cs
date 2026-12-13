using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Design;

/// <summary>The divergence decisions in the SQLite database of the instance (skeleton).</summary>
public sealed class SqliteDivergenceDecisionJournal(SqliteStateDatabase database) : IDivergenceDecisionJournalGateway
{
    public SqliteStateDatabase Database { get; } = database;

    public bool Record(TeamSpaceId teamSpaceId, DivergenceDecided decided, int limit, Func<IReadOnlyList<DivergenceDecided>, bool> admits) => false;

    public IReadOnlyList<DivergenceDecided> Decisions(TeamSpaceId teamSpaceId, int limit) => [];
}
