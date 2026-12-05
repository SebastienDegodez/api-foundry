using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>Where a team space keeps its contracts: a repository and the pattern of the files in it (E1.1).</summary>
public sealed record ContractSource(RepositoryName Repository, ContractFilePattern Files);
