namespace Foundry.Domain.Access;

/// <summary>A pipeline trusted now with the contract of an API (EP-007).</summary>
public sealed record TrustedPipeline(PipelineAccess Access, PipelineOrigin Origin);
