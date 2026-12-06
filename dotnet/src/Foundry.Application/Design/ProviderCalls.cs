using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>How many times a provider was called over the period.</summary>
public sealed record ProviderCalls(AiProvider Provider, long Calls);
