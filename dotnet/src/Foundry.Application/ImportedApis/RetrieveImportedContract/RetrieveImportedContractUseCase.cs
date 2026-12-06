using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ImportedApis;

/// <summary>
/// Query: the contract of an API Microcks has imported, read unchanged (E1.1), to inspect, audit and generate from like an
/// uploaded file; refused with <see cref="ImportedApiNotFoundException"/> when Microcks holds no such API.
/// </summary>
public sealed class RetrieveImportedContractUseCase(IMicrocksContractsGateway microcks)
{
    public ContractDocument Retrieve(ApiIdentity api) =>
        microcks.ContractOf(api) ?? throw new ImportedApiNotFoundException(api);
}
