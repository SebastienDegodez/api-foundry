namespace Foundry.Domain.Access;

/// <summary>
/// Where the trust in a pipeline comes from (EP-007): who gave it and when, none when Foundry did not keep it, and the authorisation; none for an
/// SDK repository trusted by its gift alone.
/// </summary>
public sealed record PipelineOrigin(RoleTrace? Trace, PipelineGrant? Grant);
