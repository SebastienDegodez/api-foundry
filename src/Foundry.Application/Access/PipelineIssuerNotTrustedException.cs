namespace Foundry.Application.Access;

/// <summary>Refusal: no organisation declared by an administrator has this issuer, or it was withdrawn (EP-007). Its message is for the log: the caller is told nothing of it.</summary>
public sealed class PipelineIssuerNotTrustedException() : Exception("the organisation of this pipeline is not declared in Foundry");
