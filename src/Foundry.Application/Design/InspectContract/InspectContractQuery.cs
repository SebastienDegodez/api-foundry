using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>Query: what does this contract hold? (E1.1, E1.11)</summary>
public sealed record InspectContractQuery(ContractDocument Contract);
