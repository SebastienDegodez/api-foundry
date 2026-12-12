// Skeleton of the red acceptance tests (EP-001-S04): DELIVER gives it its behaviour and removes this pragma.
#pragma warning disable CS9113, CA1822
using Foundry.Application.Catalogue;
using Foundry.Application.Shared.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The operations of each API of the catalogue kept as files in the directory shared by the replicas
/// (<c>foundry.decisions.directory</c>), under <c>.catalogue/operations/</c>, one document per API (FR-103).
/// </summary>
public sealed class FileApiOperationsStore(string directory) : IApiOperationsStoreGateway
{
    public void Write(ApiIdentity api, ContractDescription operations)
    {
    }

    public ContractDescription? Read(ApiIdentity api) => null;
}
