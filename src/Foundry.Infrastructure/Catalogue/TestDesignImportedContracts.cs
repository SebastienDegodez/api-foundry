using Foundry.Application.Catalogue;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IImportedContracts"/> (FR-301): asks Test design's published
/// <see cref="RetrieveImportedContractUseCase"/>. The composition of the two contexts lives here, never in a use case.
/// </summary>
public sealed class TestDesignImportedContracts(RetrieveImportedContractUseCase imported) : IImportedContracts
{
    public ValueTask<ContractDocument> InForceAsync(ApiIdentity api, CancellationToken cancellationToken) => imported.RetrieveAsync(api, cancellationToken);
}
