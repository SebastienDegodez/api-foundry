using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>Query: whether Foundry knows this team space, asked before what a call of the Administration wants to do with it (A2.2).</summary>
public sealed record CheckSpaceKnownQuery(TeamSpaceId Space);
