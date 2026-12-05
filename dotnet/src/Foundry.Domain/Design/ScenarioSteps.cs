namespace Foundry.Domain.Design;

/// <summary>
/// The step texts of a scenario: those of the <c>Background</c> it inherits (the feature's, then its rule's) and its
/// own. Linking a scenario to an operation (E1.3) reads its own steps; a workflow (E3.1) runs them all, the background
/// first.
/// </summary>
public sealed record ScenarioSteps
{
    public ScenarioSteps(IEnumerable<string> background, IEnumerable<string> own)
    {
        Background = [.. background];
        Own = [.. own];
    }

    public IReadOnlyList<string> Background { get; }

    public IReadOnlyList<string> Own { get; }

    /// <summary>The steps the scenario runs: the background's, then its own.</summary>
    internal IReadOnlyList<string> Run() => [.. Background.Concat(Own)];

    public bool Equals(ScenarioSteps? other) =>
        other is not null && Background.SequenceEqual(other.Background) && Own.SequenceEqual(other.Own);

    public override int GetHashCode() => Own.Aggregate(Background.Aggregate(0, HashCode.Combine), HashCode.Combine);
}
