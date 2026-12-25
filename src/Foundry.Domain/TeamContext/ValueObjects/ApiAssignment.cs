using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>An API, by name and so every version included, and the one team space an administrator of the instance assigns it to (A4.1).</summary>
public sealed record ApiAssignment(ApiName Api, TeamSpaceId Space);
