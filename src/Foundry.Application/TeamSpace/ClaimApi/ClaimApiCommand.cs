using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>Command: a person claims an API without owner for their team space (A4.4).</summary>
public sealed record ClaimApiCommand(ApiClaimId Id, TeamSpaceId Space, ApiName Api);
