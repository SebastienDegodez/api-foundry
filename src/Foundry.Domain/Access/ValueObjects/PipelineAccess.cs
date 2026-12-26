using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Access;

/// <summary>What a pipeline may read, and whose it is (EP-007): the contract of one API, and the repository on its forge, by the name a person reads.</summary>
public sealed record PipelineAccess(ApiName Api, RepositoryName Repository);
