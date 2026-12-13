namespace Foundry.Domain.Proposal;

/// <summary>
/// How an example was made, and who accepted it and when: <see cref="Reviewer.TeamRule"/>, undated, when no person did
/// (FR-104).
/// </summary>
public sealed record ExampleReview(ExampleProduction Production, ExampleAcceptance Acceptance)
{
    /// <summary>An example accepted by this reviewer, when is not known.</summary>
    public ExampleReview(ExampleProduction production, Reviewer reviewer)
        : this(production, new ExampleAcceptance(reviewer, null))
    {
    }

    /// <summary>Who reviewed the example: <see cref="Reviewer.TeamRule"/> when no person did.</summary>
    public Reviewer Reviewer => Acceptance.Reviewer;

    /// <summary>Whether a person reviewed the example: not when the team's rule accepted it.</summary>
    public bool ByAPerson()
    {
        return Acceptance.ByAPerson();
    }
}
