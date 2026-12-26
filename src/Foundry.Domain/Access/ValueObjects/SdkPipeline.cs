namespace Foundry.Domain.Access;

/// <summary>An SDK repository given to Foundry, whose pipeline reads the contract of its API (EP-007), who gave it and when; none for one given before Foundry kept it.</summary>
public sealed record SdkPipeline(PipelineAccess Access, RoleTrace? Given);
