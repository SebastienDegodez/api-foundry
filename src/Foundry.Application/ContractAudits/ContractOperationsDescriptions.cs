using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Shared.Contract;
using Foundry.Application.Shared.ContractAudits;

namespace Foundry.Application.ContractAudits;

/// <summary>
/// The implementation of <see cref="IContractOperations"/> (FR-103): the operations a contract text describes, read by
/// <see cref="IContractDescriptions"/>; none when the text is not an OpenAPI 3.x document or is beyond the bounds of its
/// description. No entry point: the catalogue's adapter calls it through the interface, the composition root registers it.
/// </summary>
public sealed class ContractOperationsDescriptions(IContractDescriptions descriptions) : IContractOperations
{
    public ContractDescription? Operations(string content)
    {
        try
        {
            return descriptions.Operations(content);
        }
        catch (ContractNotReadableException)
        // Stryker disable once Block : Stryker ends the mutated method with return default, the null this block returns
        {
            return null;
        }
    }
}
