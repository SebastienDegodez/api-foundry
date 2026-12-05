using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>Query: the contract files a pattern finds on a branch (E5.6).</summary>
public sealed record FindRepositoryContractsQuery(TeamSpaceId TeamSpaceId, RepositoryBranch Branch, ContractFilePattern ContractFiles);
