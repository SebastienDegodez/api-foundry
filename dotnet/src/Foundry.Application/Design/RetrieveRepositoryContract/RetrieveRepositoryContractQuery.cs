using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>Query: the contract file at this location of a git repository, for a person of this team space (E1.1, §11 Isolation).</summary>
public sealed record RetrieveRepositoryContractQuery(TeamSpaceId TeamSpaceId, ContractLocation Location);
