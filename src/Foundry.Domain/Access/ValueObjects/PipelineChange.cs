namespace Foundry.Domain.Access;

/// <summary>What a decision changes: the pipeline and its API, and the authorisation it now has; none once it is revoked (EP-007).</summary>
public sealed record PipelineChange(PipelineAccess Access, PipelineGrant? Grant);
