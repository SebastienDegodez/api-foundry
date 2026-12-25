using Foundry.Domain.SharedKernel;
using Foundry.SharedKernel.Events;

namespace Foundry.Application.TeamSpace.Published;

/// <summary>
/// Published event (A4.1): an administrator of the instance assigned this API to this team space alone, or withdrew it from it when
/// <paramref name="Assigned"/> is false. Access withdraws the rights on this one API that count no more.
/// </summary>
public sealed record ApiAssignmentDecided(ApiName Api, TeamSpaceId Space, bool Assigned, string Person, DateTimeOffset At) : IDomainEvent;
