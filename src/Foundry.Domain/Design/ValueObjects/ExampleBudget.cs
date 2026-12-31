namespace Foundry.Domain.Design;

/// <summary>
/// What one technique may still design in a generation (E1.2): at most <see cref="Examples"/> examples and its equal share of the
/// <see cref="Characters"/> characters of the generation, those of the bodies, the parameters and the headers of its examples and
/// of what it could not cover: more would make a file the delivery checks refuse as too large. Each technique has its own share,
/// so that the bounds of a wide message never take the place of a nominal example.
/// An example is designed as long as something is left, in contract order: the same contract always stops at the same one.
/// </summary>
internal sealed class ExampleBudget
{
    internal const int Examples = 5_000;
    internal const long Characters = 2_000_000;

    /// <summary>What a field reported not covered counts for.</summary>
    internal const int GapCharacters = 10;

    private Quota left;
    private bool refused;

    private ExampleBudget(Quota left)
    {
        this.left = left;
    }

    internal static ExampleBudget OfOneTechniqueAmong(int techniques) => new(new Quota(Examples, Characters / techniques));

    /// <summary>
    /// The budget of the nominal examples of a GraphQL API, which may take the whole generation: each operation gets its own before
    /// any gets a second one, as those of the other techniques are left out first (<see cref="GraphQlCalls"/>).
    /// </summary>
    internal static ExampleBudget OfEveryOperation() => new(new Quota(int.MaxValue, Characters));

    /// <summary>The budget of a design whose examples something else bounds: the scenarios of a file, the steps of a workflow.</summary>
    internal static ExampleBudget Unbounded() => new(new Quota(int.MaxValue, long.MaxValue));

    /// <summary>Whether nothing is left.</summary>
    internal bool IsSpent() => left.Places <= 0 || left.Characters <= 0;

    /// <summary>Whether an example was refused: no other is designed from then on.</summary>
    internal bool HasRefused() => refused;

    /// <summary>Takes one more example; whether it is kept, as something was left.</summary>
    internal bool Takes(ExampleExchange designed)
    {
        refused = refused || IsSpent();
        left = left.Less(new Quota(1, designed.Characters()));
        return !refused;
    }

    internal void Spend(IReadOnlyCollection<CoverageGap> gaps) => left = left.Less(new Quota(0, (long)gaps.Count * GapCharacters));
}
