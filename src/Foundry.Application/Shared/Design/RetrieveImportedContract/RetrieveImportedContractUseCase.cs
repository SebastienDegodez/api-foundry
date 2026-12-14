using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// Query: the contract of an API Microcks has imported, read unchanged (E1.1), to inspect, audit and generate from like an
/// uploaded file; refused with <see cref="ImportedApiNotFoundException"/> when Microcks holds no such API.
/// </summary>
public sealed class RetrieveImportedContractUseCase(IMicrocksContractsGateway microcks)
{
    /// <summary>The synchronous read stays for the callers that are still synchronous (another context's port).</summary>
    public ContractDocument Retrieve(ApiIdentity api) => ContractDocument.OfImported(api, microcks.ContractOf(api));

    public async ValueTask<ContractDocument> RetrieveAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ContractDocument.OfImported(api, await microcks.ContractOfAsync(api, cancellationToken));
}
