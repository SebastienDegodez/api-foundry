using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// What a submission could not cover, in submission order; empty when it covers everything (E1.2, E5.2).
/// </summary>
public sealed record CoverageReport(ValueList<CoverageGap> Gaps);
