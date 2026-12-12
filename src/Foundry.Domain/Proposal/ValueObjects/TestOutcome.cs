namespace Foundry.Domain.Proposal;

/// <summary>How a test of Microcks ended for one example it replayed (FR-104): passed or failed.</summary>
public enum TestOutcome
{
    Passed,
    Failed,
}

/// <summary>What a <see cref="TestOutcome"/> tells.</summary>
public static class TestOutcomes
{
    /// <summary>The outcome of a step Microcks marks a success or not.</summary>
    public static TestOutcome Of(bool success) => success ? TestOutcome.Passed : TestOutcome.Failed;

    /// <summary>The kebab-case code: <c>passed</c>, <c>failed</c>.</summary>
    public static string Text(this TestOutcome outcome) => EnumCodes.Kebab(outcome.ToString());

    /// <summary>The outcome of this code; <see cref="ArgumentOutOfRangeException"/> for a code no outcome writes.</summary>
    public static TestOutcome WithText(string text)
    {
        // Stryker disable once String : exception message
        return Enum.GetValues<TestOutcome>().Cast<TestOutcome?>().FirstOrDefault(outcome => outcome!.Value.Text() == text)
            ?? throw new ArgumentOutOfRangeException(nameof(text), text, "not a test outcome");
    }
}
