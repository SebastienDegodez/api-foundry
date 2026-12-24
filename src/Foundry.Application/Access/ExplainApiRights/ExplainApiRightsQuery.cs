using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>Query: why each group and each person has a right on an API of a team space (A2.2).</summary>
public sealed record ExplainApiRightsQuery(TeamSpaceId Space, ApiName Api);
