namespace Foundry.Domain.Access;

/// <summary>When a step of a request was recorded: by whom and at which instant, and the roles the person had been given there until then.</summary>
public sealed record JoinMoment(RoleTrace Trace, RolesGiven Until);
