using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace;

/// <summary>Query: what a team space reads of its last claim on an API (A4.9), and whether the person may claim it or take the claim back.</summary>
public sealed record RetrieveApiClaimQuery(TeamSpaceId Space, ApiName Api);
