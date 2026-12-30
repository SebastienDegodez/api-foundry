namespace Foundry.Domain.Contract;

/// <summary>The findings of one type in one audit (E1.9), never none.</summary>
public sealed record TypeTally(FindingType Type, Findings Findings);
