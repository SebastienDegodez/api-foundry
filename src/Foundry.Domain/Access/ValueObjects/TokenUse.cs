namespace Foundry.Domain.Access;

/// <summary>
/// A call a personal token opened, and when (A6.4). Foundry tells the last use within an hour: a use that follows the one kept by less
/// than that is not kept, so that a script calling all day writes once an hour.
/// </summary>
public sealed record TokenUse(TokenFingerprint Token, DateTimeOffset At)
{
    /// <summary>How late the last use told may be.</summary>
    public static readonly TimeSpan Precision = TimeSpan.FromHours(1);

    /// <summary>The instant up to which a use kept says too little: this one takes its place.</summary>
    public DateTimeOffset Outdates => At - Precision;

    /// <summary>Whether this use is worth keeping once <paramref name="kept"/> is; always when none is.</summary>
    public bool Replaces(DateTimeOffset? kept) => kept is null || kept <= Outdates;
}
