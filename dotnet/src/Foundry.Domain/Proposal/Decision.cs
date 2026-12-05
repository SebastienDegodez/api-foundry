namespace Foundry.Domain.Proposal;

/// <summary>
/// The state of a review item under human decision (E1.5, E1.13): pending until a person accepts or rejects it, or
/// until the explicit rule of the team accepts it automatically (E4.3), withdrawn when a person cancels that
/// acceptance after approval (E4.3); what the journal records is a <see cref="VerdictKind"/>.
/// </summary>
public enum Decision
{
    Pending,
    Accepted,
    AutomaticallyAccepted,
    Rejected,
    Withdrawn,
}

/// <summary>What a <see cref="Decision"/> tells.</summary>
public static class DecisionExtensions
{
    /// <summary>Whether the item still leaves with the delivery.</summary>
    public static bool Leaves(this Decision decision) => decision is not (Decision.Rejected or Decision.Withdrawn);
}
