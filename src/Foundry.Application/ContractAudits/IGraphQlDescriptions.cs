using Foundry.Application.ContractAudits.Published;

namespace Foundry.Application.ContractAudits;

/// <summary>
/// Port of the description of a GraphQL schema text, read alone, without fetching anything. Refuses with
/// <see cref="ContractNotReadableException"/> a text that is no GraphQL schema, or is beyond its bounds.
/// </summary>
public interface IGraphQlDescriptions
{
    ContractGraphQl Schema(string content);
}
