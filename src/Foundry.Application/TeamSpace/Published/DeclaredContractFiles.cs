using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace.Published;

/// <summary>The repository and the files a team space declared as its contracts.</summary>
public sealed record DeclaredContractFiles(RepositoryName Repository, ContractFilePattern Files);
