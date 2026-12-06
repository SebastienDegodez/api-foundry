namespace Foundry.Domain.Proposal;

/// <summary>A verdict with who gave it and when (E1.13).</summary>
public sealed record Ruling(Verdict Verdict, DecisionStamp Stamp);
