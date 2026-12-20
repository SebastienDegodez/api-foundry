using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The distinct contract / traffic divergences of one operation of an API (FR-102, EP-001-S24): its key, its breaking and
/// non-breaking divergences and how many of them its team accepted. Numbers only, never a value of the traffic.
/// </summary>
public sealed record OperationDivergence(OperationKey Operation, DivergenceCounts Counts);
