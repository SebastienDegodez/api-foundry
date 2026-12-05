using Foundry.Domain.Design;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// Port: the hosts a contract's servers name (E2.17): those of its <c>servers</c>, at its root, its paths and its
/// operations, a variable taking its default, without port; none for a relative server or a document it cannot read. And
/// the query parameters it declares as API keys: the <c>name</c> of each <c>apiKey</c> security scheme <c>in: query</c>;
/// none for a document it cannot read. Port of the Java <c>ContractServers</c>.
/// </summary>
public interface IContractServers
{
    IReadOnlyList<string> HostsOf(ContractDocument document);

    IReadOnlyList<string> QueryKeysOf(ContractDocument document);
}
