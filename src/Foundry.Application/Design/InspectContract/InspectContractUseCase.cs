using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="InspectContractQuery"/>: the overview of a REST contract or of one of events, or
/// <see cref="ContractNotSupportedException"/> from the reader for any other contract (E1.11).
/// </summary>
public sealed class InspectContractUseCase(IContractReaderGateway contractReader)
{
    public async ValueTask<ContractOverviewViewModel> HandleAsync(InspectContractQuery query, CancellationToken cancellationToken)
    {
        var contract = await contractReader.ExampleContractAsync(query.Contract, cancellationToken);
        return ContractOverviewViewModel.Of(contract);
    }
}
