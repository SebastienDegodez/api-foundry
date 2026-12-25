using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Command: an administrator of the instance assigns an API to a team space, or transfers it there (A4.1), as they typed both;
/// <paramref name="Read"/>, the partner companies they read it is open to and confirmed, none the first time.
/// </summary>
public sealed record AssignApiCommand(ApiAssignmentDecisionId Id, string? Api, string? Space, PartnersRead Read, string Person);
