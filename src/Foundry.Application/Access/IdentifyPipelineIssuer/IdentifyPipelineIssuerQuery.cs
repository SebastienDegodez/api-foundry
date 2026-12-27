namespace Foundry.Application.Access;

/// <summary>Query: the organisation of Azure DevOps whose issuer has this address, as a token not checked yet names it (EP-007).</summary>
public sealed record IdentifyPipelineIssuerQuery(string Issuer);
