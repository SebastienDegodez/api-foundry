using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>What the code of an SDK is generated from: the contract in force of the API, and the version of Kiota (EP-007).</summary>
public sealed record SdkBuild(ApiIdentity Contract, GeneratorVersion Generator);
