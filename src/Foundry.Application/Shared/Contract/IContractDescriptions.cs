using Foundry.Application.ContractAudits.Published;

namespace Foundry.Application.Shared.Contract;

/// <summary>
/// Port of the description of a contract text (FR-103): each operation with the fields of its request, their types and the
/// rules the contract gives them, read in the text alone, without fetching any reference. Refuses with
/// <see cref="ContractAudits.ContractNotReadableException"/> a text that is not an OpenAPI 3.x document.
/// </summary>
public interface IContractDescriptions
{
    ContractDescription Operations(string content);
}
