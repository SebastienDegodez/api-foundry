namespace Foundry.Domain.Catalogue;

/// <summary>How many errors and warnings an audit of the contract of an API found (FR-102): two numbers, never the findings.</summary>
public sealed record FindingCounts(int Errors, int Warnings);
