using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Command: an administrator of the instance withdraws an organisation, whose pipelines Foundry trusts no more (EP-007).</summary>
public sealed record WithdrawForgeOrganisationCommand(RoleDecisionId Id, ForgeOrganisationId Organisation);
