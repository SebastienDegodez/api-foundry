using Foundry.Application.Shared.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="InspectContractQuery"/>: the overview of a REST contract, or
/// <see cref="Shared.Design.ContractNotSupportedException"/> from the reader for any other contract (E1.11).
/// </summary>
public sealed class InspectContractUseCase(IContractReaderGateway contractReader)
{
    public ContractOverviewViewModel Inspect(InspectContractQuery query)
    {
        var contract = contractReader.Read(query.Contract);
        var api = contract.Api;
        return new ContractOverviewViewModel(api.Name.Value, api.Version.Value, [.. contract.OperationKeys()]);
    }
}
