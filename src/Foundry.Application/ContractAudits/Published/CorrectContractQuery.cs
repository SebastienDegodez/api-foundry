using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractAudits.Published;

/// <summary>
/// Query: the corrected version of a contract the caller's team space audited, by its key (<c>git:openapi.yaml</c>)
/// (E1.9, E1.15). Raises nothing, writes nothing.
/// </summary>
public sealed record CorrectContractQuery(TeamSpaceId TeamSpaceId, string Contract);
