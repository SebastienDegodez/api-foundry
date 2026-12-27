using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>The claims that closed with their team space, by its identifier.</summary>
public sealed record ClosedApiClaimsViewModel(IReadOnlyList<ClosedApiClaimViewModel> Claims);

/// <summary>One of them: the team space archived, who claimed the API and when.</summary>
public sealed record ClosedApiClaimViewModel(string Space, string Person, DateTimeOffset At)
{
    internal static ClosedApiClaimViewModel Of(TeamSpaceId space, ApiClaimStanding closed) => new(space.Value, closed.Trace.Person, closed.Trace.At);
}
