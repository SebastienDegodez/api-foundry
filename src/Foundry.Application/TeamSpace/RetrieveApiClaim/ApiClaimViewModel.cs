using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// The claim of a team space on an API: whether the person may make one now, whether they may take back the one that waits, and the last one,
/// none when there is none to tell.
/// </summary>
public sealed record ApiClaimViewModel(bool Claimable, bool Withdrawable, LastApiClaimViewModel? Claim)
{
    /// <summary>What is told of an API the person is not told of, as of one nobody claimed.</summary>
    internal static ApiClaimViewModel None { get; } = new(false, false, null);
}

/// <summary>The last claim: how it stands, and who made the step that tells it, and when.</summary>
public sealed record LastApiClaimViewModel(Guid Id, ApiClaimOutcome Outcome, string Person, DateTimeOffset At)
{
    internal static LastApiClaimViewModel Of(ApiClaimReading read)
    {
        var (id, (outcome, (person, at))) = read;
        return new(id.Value, outcome, person, at);
    }
}
