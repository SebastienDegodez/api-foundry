using Foundry.Application.ContractAudits;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractAudits.Published;

/// <summary>
/// Published query interface of Contract governance (FR-103): the operations a contract text describes, as plain records.
/// Synchronous while the downstream port it serves is. Implemented by <see cref="ContractOperationsDescriptions"/>.
/// </summary>
public interface IContractOperations
{
    /// <summary>None when the text is not an OpenAPI 3.x document or is beyond the bounds of its description.</summary>
    ContractDescription? Operations(string content);
}
