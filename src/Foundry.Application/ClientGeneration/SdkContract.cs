using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// The contract in force an SDK repository is initialised on (EP-007): the name and version of the API, and its text, whose
/// only server is the mock of the API. The whole contract is generated, so that its operations are not read apart.
/// </summary>
public sealed record SdkContract(ApiIdentity Api, string Content);
