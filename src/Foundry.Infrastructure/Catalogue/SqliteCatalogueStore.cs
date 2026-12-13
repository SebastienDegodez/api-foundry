using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>The catalogue in the SQLite database of the instance (skeleton).</summary>
public sealed class SqliteCatalogueStore(SqliteStateDatabase database) : ICatalogueStoreGateway
{
    public SqliteStateDatabase Database { get; } = database;

    public void Write(InternalCatalogue catalogue)
    {
    }

    public InternalCatalogue? Read() => null;
}
