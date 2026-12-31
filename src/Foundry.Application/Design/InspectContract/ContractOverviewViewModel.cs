using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>Read model of a loaded contract.</summary>
public sealed record ContractOverviewViewModel(string ApiName, string ApiVersion, ValueList<OperationKey> Operations, ContractKind Kind = ContractKind.Rest)
{
    /// <summary>The overview of a contract read: its API, its operations, and whether they are calls or messages.</summary>
    public static ContractOverviewViewModel Of(IExampleContract contract) =>
        new(contract.Api.Name.Value, contract.Api.Version.Value, [.. contract.OperationKeys()], contract.Kind);
}
