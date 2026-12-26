using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>The claims of the other teams, the oldest first (A4.6); none while the option is disabled.</summary>
public sealed record OtherTeamClaimsViewModel(IReadOnlyList<OtherTeamClaimViewModel> Claims)
{
    internal static OtherTeamClaimsViewModel None { get; } = new([]);
}

/// <summary>
/// One claim, and nothing more than its API, the team space that wants it and when: neither who asked nor who else would read the API.
/// <paramref name="Obstacle"/> is the reason code of what keeps the person from validating it; none when they may.
/// </summary>
public sealed record OtherTeamClaimViewModel(Guid Id, string Api, string Space, DateTimeOffset At, string? Obstacle)
{
    internal static OtherTeamClaimViewModel Of(ApiClaimEntry claimed, ClaimObstacle? obstacle)
    {
        var ((_, (id, (api, space))), (trace, _)) = claimed;
        return new(id.Value, api.Value, space.Value, trace.At, obstacle?.ToString());
    }
}
