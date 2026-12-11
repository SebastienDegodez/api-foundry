using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Read model of <see cref="ReadTrafficCountsUseCase"/> (FR-102, FR-103, NFR-02): when the counts were summed, the window
/// they cover in whole days and in whole hours, and for each API the team space owns or shares its operations. Names and
/// numbers only, never a value of the traffic.
/// </summary>
public sealed record TrafficCountsViewModel(
    DateTimeOffset? CountedAt, long WindowDays, long WindowHours, ValueList<TrafficCountsViewModel.ApiCountsView> Apis)
{
    /// <summary>The traffic of an operation some call of which was counted.</summary>
    public const string TrafficObserved = "observed";

    /// <summary>The traffic of an operation no call of which was counted: « no traffic observed » (FR-102).</summary>
    public const string NoTrafficObserved = "no-traffic-observed";

    /// <summary>An operation nobody called is never reported (E2.10), as the coverage of the contract writes it.</summary>
    public const string NotReported = ContractCoverageViewModel.NotReported;

    /// <summary>The impact of an operation observed without divergence.</summary>
    public const string NoDivergence = "none";

    /// <summary>The operations of one API, those its contract declares.</summary>
    public sealed record ApiCountsView(string ApiName, string ApiVersion, ValueList<OperationCountsView> Operations);

    /// <summary>
    /// One operation: whether traffic was observed for it, the impact shown for it, and when observed its calls, the calls
    /// each declared field appears in, its divergences and how many are breaking and non-breaking; none of these counts
    /// when no traffic was observed.
    /// </summary>
    public sealed record OperationCountsView(
        string Operation,
        string Traffic,
        string Impact,
        int? Calls,
        ValueList<FieldCountView> Fields,
        ValueList<DivergenceCountView> Divergences,
        int? Breaking,
        int? NonBreaking);

    /// <summary>A field the contract declares: where (<c>request</c> or a status), its path, and the calls it appears in.</summary>
    public sealed record FieldCountView(string Part, string Field, int Calls);

    /// <summary>One divergence: where it is, the rule that found it, its class (breaking or not) and the calls concerned.</summary>
    public sealed record DivergenceCountView(string Part, string Location, string Field, string Rule, string Impact, int Calls);
}
