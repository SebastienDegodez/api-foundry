using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;

namespace Foundry.UnitTest.HarImport;

/// <summary>
/// In-memory double of the contracts' servers: answers the host a scenario serves a contract at. The OpenAPI reader of
/// servers is proven by the infrastructure tests (Java: InMemoryContractServers).
/// </summary>
internal sealed class InMemoryContractServers : IContractServers
{
    private readonly Dictionary<string, IReadOnlyList<string>> hosts = [];
    private readonly Dictionary<string, IReadOnlyList<string>> queryKeys = [];

    public void Serve(string documentName, string host) => hosts[documentName] = [host];

    public void ServeAt(string documentName, params string[] names) => hosts[documentName] = names;

    public void ServeNowhere(string documentName) => hosts[documentName] = [];

    public void DeclareQueryKey(string documentName, string name) => queryKeys[documentName] = [name];

    public IReadOnlyList<string> QueryKeysOf(ContractDocument document) => queryKeys.GetValueOrDefault(document.Name) ?? [];

    public IReadOnlyList<string> HostsOf(ContractDocument document) => hosts.GetValueOrDefault(document.Name) ?? [];
}
