using Foundry.Application.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Design;

/// <summary>The sum of the counts in the SQLite database of the instance (skeleton).</summary>
public sealed class SqliteSummedTrafficCounts(SqliteStateDatabase database) : ISummedTrafficCountsGateway
{
    public SqliteStateDatabase Database { get; } = database;

    public SummedTrafficCounts? Read(TeamSpaceId teamSpaceId) => null;

    public void Write(TeamSpaceId teamSpaceId, SummedTrafficCounts counts)
    {
    }
}
