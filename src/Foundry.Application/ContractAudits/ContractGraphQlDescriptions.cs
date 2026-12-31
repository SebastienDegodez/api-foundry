using Foundry.Application.ContractAudits.Published;

namespace Foundry.Application.ContractAudits;

/// <summary>
/// The implementation of <see cref="IContractGraphQl"/>: what a GraphQL schema text describes, read by <see cref="IGraphQlDescriptions"/>;
/// none when the text cannot be read. No entry point: the catalogue's adapter calls it through the interface, the composition root registers it.
/// </summary>
public sealed class ContractGraphQlDescriptions(IGraphQlDescriptions descriptions) : IContractGraphQl
{
    public ContractGraphQl? Schema(string content)
    {
        try
        {
            return descriptions.Schema(content);
        }
        catch (ContractNotReadableException)
        // Stryker disable once Block : Stryker ends the mutated method with return default, the null this block returns
        {
            return null;
        }
    }
}
