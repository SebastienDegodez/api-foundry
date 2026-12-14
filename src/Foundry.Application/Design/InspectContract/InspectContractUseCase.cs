using Foundry.Application.Shared.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="InspectContractQuery"/>: the overview of a REST contract, or
/// <see cref="Shared.Design.ContractNotSupportedException"/> from the reader for any other contract (E1.11).
/// </summary>
public sealed class InspectContractUseCase(IContractReaderGateway contractReader)
{
    public async ValueTask<ContractOverviewViewModel> HandleAsync(InspectContractQuery query, CancellationToken cancellationToken)
    {
        var contract = await contractReader.ReadAsync(query.Contract, cancellationToken);
        return ContractOverviewViewModel.Of(contract);
    }
}
