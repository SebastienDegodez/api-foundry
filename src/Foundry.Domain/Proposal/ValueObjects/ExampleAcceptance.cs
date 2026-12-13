namespace Foundry.Domain.Proposal;

/// <summary>
/// Who accepted an example and when (FR-104, E1.13): the person of its last acceptance and its instant, or the team's rule,
/// undated; undated too for a journal line written before the instant was kept.
/// </summary>
public sealed record ExampleAcceptance(Reviewer Reviewer, DateTimeOffset? At)
{
    /// <summary>No person accepted the example: the team's rule did.</summary>
    public static ExampleAcceptance TeamRule { get; } = new(Reviewer.TeamRule, null);

    /// <summary>Whether a person accepted the example: not when the team's rule accepted it.</summary>
    public bool ByAPerson()
    {
        return Reviewer != Reviewer.TeamRule;
    }
}
