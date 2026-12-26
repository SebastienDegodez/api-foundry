using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>Command: a person takes back a claim of one of their team spaces (A4.4), whoever of the space made it.</summary>
public sealed record WithdrawApiClaimCommand(ApiClaimId Claim);
