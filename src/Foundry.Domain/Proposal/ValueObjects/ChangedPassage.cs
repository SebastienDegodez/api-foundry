namespace Foundry.Domain.Proposal;

/// <summary>A change as its reviewer reads it: the lines around it, those removed and those added, and the line of the contract the first one is.</summary>
public sealed record ChangedPassage(int Line, LineDifferences Lines);
