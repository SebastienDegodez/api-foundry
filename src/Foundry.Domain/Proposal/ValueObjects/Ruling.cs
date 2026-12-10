namespace Foundry.Domain.Proposal;

/// <summary>A verdict with who gave it and when (E1.13).</summary>
public sealed record Ruling(Verdict Verdict, DecisionStamp Stamp)
{
    /// <summary>Whether a person accepted the item.</summary>
    internal bool Accepts()
    {
        return Verdict.Decision == VerdictKind.Accepted;
    }

    internal Reviewer Reviewer()
    {
        return Stamp.Reviewer;
    }
}
