namespace Foundry.Domain.Design;

/// <summary>The coverage of one contract by its calls (Java <c>CoverageReport</c>, renamed: Proposal has its own): its findings, the calls that counted for it and what it did not list (E2.18).</summary>
public sealed record TrafficCoverageReport(CoverageFindings Findings, CoverageTotals Totals)
{
    public CoverageOmissions Omissions => Totals.Omissions;

    /// <summary>How many calls counted for the contract: none means no traffic observed.</summary>
    public int Calls => Totals.Calls;
}
