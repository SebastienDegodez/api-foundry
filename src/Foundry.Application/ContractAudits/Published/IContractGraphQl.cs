namespace Foundry.Application.ContractAudits.Published;

/// <summary>Published query interface of Contract governance: what a GraphQL schema text describes. Implemented by ContractGraphQlDescriptions.</summary>
public interface IContractGraphQl
{
    /// <summary>None when the text is no GraphQL schema or is beyond the bounds of its description.</summary>
    ContractGraphQl? Schema(string content);
}
