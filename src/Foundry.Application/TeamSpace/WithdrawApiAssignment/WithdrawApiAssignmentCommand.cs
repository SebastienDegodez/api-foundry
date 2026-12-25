using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Command: an administrator of the instance withdraws the assignment of an API (A4.1), as they typed its name;
/// <paramref name="Read"/>, the partner companies they read it is open to and confirmed, none the first time.
/// </summary>
public sealed record WithdrawApiAssignmentCommand(ApiAssignmentDecisionId Id, string? Api, PartnersRead Read, string Person);
