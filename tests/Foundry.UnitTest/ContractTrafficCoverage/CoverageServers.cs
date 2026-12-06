using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;

namespace Foundry.UnitTest.ContractTrafficCoverage;

/// <summary>
/// In-memory double of the contracts' servers: the API keys a scenario declares in the query of a contract, no host. The
/// OpenAPI reader of the security schemes is proven by the infrastructure tests.
/// </summary>
internal sealed class CoverageServers : IContractServers
{
    private readonly Dictionary<string, IReadOnlyList<string>> queryKeys = [];
    private readonly HashSet<string> unreadable = [];

    public void DeclareQueryKey(string documentName, string name) => queryKeys[documentName] = [name];

    /// <summary>Reading its keys fails, as a reader that cannot read the document would.</summary>
    public void FailOn(string documentName) => unreadable.Add(documentName);

    public IReadOnlyList<string> HostsOf(ContractDocument document) => [];

    public IReadOnlyList<string> QueryKeysOf(ContractDocument document) =>
        unreadable.Contains(document.Name)
            ? throw new InvalidOperationException("unreadable " + document.Name)
            : queryKeys.GetValueOrDefault(document.Name) ?? [];
}
