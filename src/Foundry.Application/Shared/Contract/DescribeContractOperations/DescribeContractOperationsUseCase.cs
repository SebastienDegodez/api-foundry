// Skeleton of the red acceptance tests (EP-001-S04): DELIVER gives it its behaviour and removes this pragma.
#pragma warning disable CS9113, CA1822
namespace Foundry.Application.Shared.Contract;

/// <summary>
/// Published query of Contract governance (FR-103): the operations a contract text describes, read by
/// <see cref="IContractDescriptions"/>; none when the text is not an OpenAPI 3.x document.
/// </summary>
public sealed class DescribeContractOperationsUseCase(IContractDescriptions descriptions)
{
    public ContractDescription? Describe(string content) => null;
}
