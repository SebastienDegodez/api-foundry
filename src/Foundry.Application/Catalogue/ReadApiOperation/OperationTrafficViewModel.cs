namespace Foundry.Application.Catalogue;

/// <summary>
/// The traffic counted of the API as its card shows it (FR-103, NFR-03, EP-001-S11): how many of the operations of the
/// version in force were observed in the window, out of how many, when the pass counted them, how long ago to the whole
/// minute below, and whether that is strictly beyond the staleness threshold of the instance. A dated fact, never an alert.
/// </summary>
public sealed record ApiTrafficViewModel(int Observed, int Operations, DateTimeOffset CountedAt, TimeSpan Age, bool Stale);

/// <summary>
/// The traffic counted of the operation asked (FR-103, NFR-02, NFR-03, EP-001-S11): whether it was observed in the window,
/// its calls, when the pass counted them, how long ago and whether that is stale; and, once observed, the calls each field
/// of its request the counts cover appears in, zero for one no call carried. Names and numbers only, never a value.
/// </summary>
public sealed record OperationTrafficViewModel(
    bool Observed,
    int Calls,
    DateTimeOffset CountedAt,
    TimeSpan Age,
    bool Stale,
    IReadOnlyList<FieldTrafficViewModel> Fields);

/// <summary>A field of the request, by its name on the page, and the calls of the operation it appears in.</summary>
public sealed record FieldTrafficViewModel(string Name, int Calls);
