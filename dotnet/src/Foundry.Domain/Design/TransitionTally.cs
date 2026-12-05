namespace Foundry.Domain.Design;

/// <summary>
/// The transitions covered, those the examples describe, on the transitions possible, those they describe or the team
/// declares (E3.5).
/// </summary>
public sealed record TransitionTally(int Covered, int Possible)
{
    internal static TransitionTally None() => new(0, 0);

    internal TransitionTally Plus(TransitionTally other) => new(Covered + other.Covered, Possible + other.Possible);
}
