using System.Diagnostics.CodeAnalysis;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// Handles <see cref="RetrieveImportedContractTextQuery"/> (EP-001-S03): the text of the contract Microcks holds for an
/// imported API, read through <see cref="IMicrocksContractsGateway"/>; none when Microcks holds none; refused with
/// <see cref="MicrocksUnavailableException"/> when Microcks does not answer.
/// </summary>
public sealed class RetrieveImportedContractTextUseCase
{
    private readonly IMicrocksContractsGateway microcks;

    public RetrieveImportedContractTextUseCase(IMicrocksContractsGateway microcks)
    {
        this.microcks = microcks;
    }

    /// <summary>Skeleton (DISTILL): answers none until DELIVER reads <see cref="microcks"/>.</summary>
    [SuppressMessage("Performance", "CA1822", Justification = "Skeleton (DISTILL): DELIVER reads the instance")]
    public ImportedContractText? Handle(RetrieveImportedContractTextQuery query) => null;
}
