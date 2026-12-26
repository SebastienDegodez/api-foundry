using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>Command: an administrator of the instance lets the other teams validate a claim, or keeps it for the administrators (A4.7); none changes nothing.</summary>
public sealed record DecideOtherTeamValidationCommand(OtherTeamValidationDecisionId Id, bool? Active);
