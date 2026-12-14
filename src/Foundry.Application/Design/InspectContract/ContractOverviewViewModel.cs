using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>Read model of a loaded contract.</summary>
public sealed record ContractOverviewViewModel(string ApiName, string ApiVersion, ValueList<OperationKey> Operations)
{
    /// <summary>The overview of a REST contract read: its API and its operations.</summary>
    internal static ContractOverviewViewModel Of(RestContract contract) =>
        new(contract.Api.Name.Value, contract.Api.Version.Value, [.. contract.OperationKeys()]);
}
