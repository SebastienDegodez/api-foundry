namespace Foundry.Domain.Access;

/// <summary>An organisation of Azure DevOps whose pipelines Foundry trusts (EP-007): its identifier, and the name it was declared under.</summary>
public sealed record ForgeOrganisation(ForgeOrganisationId Id, ForgeOrganisationName Name);
