namespace Foundry.Domain.Proposal;

/// <summary>How an example was made, and who reviewed it: <see cref="Reviewer.TeamRule"/> when no person did (FR-104).</summary>
public sealed record ExampleReview(ExampleProduction Production, Reviewer Reviewer)
{
    /// <summary>Whether a person reviewed the example: not when the team's rule accepted it.</summary>
    public bool ByAPerson()
    {
        return Reviewer != Reviewer.TeamRule;
    }
}
