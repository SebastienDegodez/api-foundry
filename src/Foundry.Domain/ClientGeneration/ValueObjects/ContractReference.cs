using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>A contract as Foundry names it to the CI of an SDK repository: « payments-team/acme-payments-api @ 3f9c2a1… » (EP-007).</summary>
public sealed record ContractReference(RepositoryName Repository, ContractCommit Commit);
