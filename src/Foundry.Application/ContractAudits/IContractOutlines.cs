using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.Contract;

namespace Foundry.Application.ContractAudits;

/// <summary>
/// Port: reads a contract's text into what the audit rules read of it (E1.9). Refused with
/// <see cref="ContractNotReadableException"/> when the text is not an OpenAPI 3 contract the audit can walk.
/// </summary>
public interface IContractOutlines
{
    ContractOutline Outline(string content);
}
