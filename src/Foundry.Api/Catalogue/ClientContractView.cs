using Foundry.Application.Catalogue;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The contract in force of an API served to a typed client's generator as JSON (EP-004-S02): the <c>name</c> and
/// <c>version</c> of the API and the <c>content</c> of its contract, YAML, whose only server is the mock of the API; to a partner,
/// the part open to their company and the mock of that company (EP-006-S10).
/// </summary>
internal sealed record ClientContractView(string Name, string Version, string Content)
{
    public static ClientContractView Of(ClientContractViewModel contract) =>
        new(contract.Api.Name.Value, contract.Api.Version.Value, contract.Content);
}
