namespace Foundry.Domain.Design;

/// <summary>
/// What a measure counted besides its findings: the calls that counted for the contract, listed or not, and what it did
/// not list (E2.18, §11 Données).
/// </summary>
public sealed record CoverageTotals(int Calls, CoverageOmissions Omissions);
