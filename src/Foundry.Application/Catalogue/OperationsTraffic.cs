namespace Foundry.Application.Catalogue;

/// <summary>
/// The traffic counts of the operations of an API as a pass of the projection kept them beside their description
/// (FR-103, NFR-02, NFR-03, EP-001-S11): when the pass counted them, then for each operation described its calls in the
/// window and the calls of each field of its request the counts cover. Names and numbers only, never a value.
/// </summary>
public sealed record OperationsTraffic(DateTimeOffset CountedAt, IReadOnlyList<OperationTraffic> Operations);

/// <summary>
/// An operation described, by its key: its calls in the window, none of them when nobody called it, and, when it was
/// observed, the calls of each field of the body of its request, zero for one no call carried.
/// </summary>
public sealed record OperationTraffic(string Key, int Calls, IReadOnlyList<FieldTraffic> Fields);

/// <summary>A field of the request, by the name the page gives it, and the calls it appears in.</summary>
public sealed record FieldTraffic(string Name, int Calls);
