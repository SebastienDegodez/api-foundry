using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Command: an administrator of the instance declares an organisation of Azure DevOps, whose pipelines Foundry then trusts (EP-007).</summary>
public sealed record DeclareForgeOrganisationCommand(RoleDecisionId Id, TypedForgeOrganisation Organisation);
