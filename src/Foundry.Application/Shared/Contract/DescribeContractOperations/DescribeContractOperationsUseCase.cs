using Foundry.Application.Shared.ContractAudits;

namespace Foundry.Application.Shared.Contract;

/// <summary>
/// Published query of Contract governance (FR-103): the operations a contract text describes, read by
/// <see cref="IContractDescriptions"/>; none when the text is not an OpenAPI 3.x document or is beyond the bounds of its
/// description.
/// </summary>
public sealed class DescribeContractOperationsUseCase(IContractDescriptions descriptions)
{
    public ContractDescription? Describe(string content)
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
