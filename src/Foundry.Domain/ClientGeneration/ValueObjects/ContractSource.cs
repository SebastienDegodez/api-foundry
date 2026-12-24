using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>Where the owner team keeps the contract of an API: the file at this path of its repository (EP-007).</summary>
public sealed record ContractSource(RepositoryName Repository, RepositoryPath Path);
