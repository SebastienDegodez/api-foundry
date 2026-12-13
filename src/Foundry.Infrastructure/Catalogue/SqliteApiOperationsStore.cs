using Foundry.Application.Catalogue;
using Foundry.Application.Shared.Contract;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>The operations of each API in the SQLite database of the instance (skeleton).</summary>
public sealed class SqliteApiOperationsStore(SqliteStateDatabase database) : IApiOperationsStoreGateway
{
    public SqliteStateDatabase Database { get; } = database;

    public void Write(ApiIdentity api, ContractDescription operations)
    {
    }

    public ContractDescription? Read(ApiIdentity api) => null;
}
