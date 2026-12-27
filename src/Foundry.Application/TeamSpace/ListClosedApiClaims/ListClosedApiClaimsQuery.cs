using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace;

/// <summary>Query: the claims on this API that the archiving of a team space of the person closed (A2.2).</summary>
public sealed record ListClosedApiClaimsQuery(ApiName Api);
