using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>Query: the rights given on single APIs of a team space, the APIs one may be given on, and the journal of the decisions (A2.2, principle 7).</summary>
public sealed record ListApiRightsQuery(TeamSpaceId Space);
