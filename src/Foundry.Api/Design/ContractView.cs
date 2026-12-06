using Foundry.Application.Design;

namespace Foundry.Api.Design;

/// <summary>A loaded contract as JSON: API name, version and operation keys (Java <c>ContractResource.ContractView</c>).</summary>
internal sealed record ContractView(string ApiName, string ApiVersion, IReadOnlyList<string> Operations)
{
    public static ContractView Of(ContractOverviewViewModel overview) =>
        new(overview.ApiName, overview.ApiVersion, [.. overview.Operations.Select(operation => operation.Value)]);
}
