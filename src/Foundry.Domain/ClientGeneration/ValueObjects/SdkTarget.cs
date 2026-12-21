using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>What an SDK repository serves: one API, in one language (EP-007, P4.10).</summary>
public sealed record SdkTarget(ApiName Api, ClientLanguage Language);
