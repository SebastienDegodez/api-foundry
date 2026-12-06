using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>Read model of a loaded contract (Java <c>ContractOverview</c>).</summary>
public sealed record ContractOverviewViewModel(string ApiName, string ApiVersion, ValueList<OperationKey> Operations);
