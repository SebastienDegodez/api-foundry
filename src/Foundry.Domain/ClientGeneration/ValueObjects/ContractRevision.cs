using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>A version of the contract of an API, and where its text is in git (EP-007).</summary>
public sealed record ContractRevision(ApiVersion Version, ContractOrigin Origin);
