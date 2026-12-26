namespace Foundry.Application.Access;

/// <summary>Refusal: no organisation declared by an administrator has this issuer, or it was withdrawn (EP-007). The caller is told nothing of it.</summary>
public sealed class PipelineIssuerNotTrustedException : Exception;
