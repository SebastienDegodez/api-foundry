namespace Foundry.Application.Shared;

/// <summary>
/// Refusal of a decision on a proposal, or of a pull request, asked by an agent or another program with the token of a person (PRD-access,
/// A6.8): whatever the rights of that person, somebody reads what an agent proposes before it leaves Foundry.
/// </summary>
public sealed class ReviewNeedsAPersonException() : Exception(Reason)
{
    public const string Reason = "ReviewNeedsAPerson";
}
