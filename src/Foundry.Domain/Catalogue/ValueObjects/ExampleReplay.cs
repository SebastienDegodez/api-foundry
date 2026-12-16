namespace Foundry.Domain.Catalogue;

/// <summary>
/// The last test of Microcks that replayed an example (FR-104, EP-001-S13): how it ended, and when it was launched. The last
/// test decides: a success followed by a failure is a failure.
/// </summary>
public sealed record ExampleReplay(ReplayOutcome Outcome, DateTimeOffset At)
{
    /// <summary>The last test of this outcome code (<c>passed</c>, <c>failed</c>); none for a code no outcome writes.</summary>
    public static ExampleReplay? Of(string outcome, DateTimeOffset at) =>
        Enum.GetValues<ReplayOutcome>().Where(known => TextOf(known) == outcome).Select(known => new ExampleReplay(known, at)).FirstOrDefault();

    /// <summary>The code of its outcome: <c>passed</c>, <c>failed</c>.</summary>
    public string OutcomeText() => TextOf(Outcome);

    /// <summary>Whether the last test passed.</summary>
    public bool Passed() => Outcome == ReplayOutcome.Passed;

    private static string TextOf(ReplayOutcome outcome) => outcome.ToString().ToLowerInvariant();
}
