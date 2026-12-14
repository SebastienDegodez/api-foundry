using Foundry.Application.ContractAudits.Published;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The traffic counts of the operations of an API as a pass of the projection kept them beside their description
/// (FR-103, NFR-02, NFR-03, EP-001-S11): when the pass counted them, then for each operation described its calls in the
/// window and the calls of each field of its request the counts cover. Names and numbers only, never a value.
/// </summary>
public sealed record OperationsTraffic(DateTimeOffset CountedAt, IReadOnlyList<OperationTraffic> Operations)
{
    /// <summary>
    /// The traffic of each operation the contract describes, as Test design counted the API in the window that ends at the
    /// pass: an operation of no call counted is not observed, and the API with no call counted has none observed.
    /// </summary>
    public static OperationsTraffic Of(DateTimeOffset countedAt, ContractDescription described, ObservedApiTraffic? observed)
    {
        var counted = (observed?.Operations ?? []).ToDictionary(operation => operation.Key, StringComparer.Ordinal);
        return new(countedAt, [.. described.Operations.Select(operation => OperationTraffic.Of(operation, counted.GetValueOrDefault(operation.Key)))]);
    }

    /// <summary>How many of the operations were observed.</summary>
    public int ObservedOperations() => Operations.Count(operation => operation.IsObserved());

    /// <summary>The traffic of the operation of that key; none when the pass did not describe it.</summary>
    public OperationTraffic? Of(string key) => Operations.FirstOrDefault(operation => operation.Key == key);
}

/// <summary>
/// An operation described, by its key: its calls in the window, none of them when nobody called it, and, when it was
/// observed, the calls of each field of the body of its request, zero for one no call carried.
/// </summary>
public sealed record OperationTraffic(string Key, int Calls, IReadOnlyList<FieldTraffic> Fields)
{
    private const string Body = "body";
    private const string ArrayItems = "[]";

    /// <summary>
    /// The traffic of this operation as counted: each field of the body of its request, zero when no call carried it; none
    /// for a parameter, which the counts do not cover, nor for a field of the items of an array, which they do not walk.
    /// </summary>
    public static OperationTraffic Of(DescribedOperation described, ObservedOperationTraffic? observed) => observed is { Calls: > 0 } seen
        ? new(described.Key, seen.Calls, [.. described.Fields.Where(IsCounted).Select(field => FieldTraffic.Of(field, seen))])
        : new(described.Key, 0, []);

    /// <summary>Whether a call of the operation was counted in the window.</summary>
    public bool IsObserved() => Calls > 0;

    private static bool IsCounted(DescribedField field) => field.Place == Body && !field.Name.Contains(ArrayItems, StringComparison.Ordinal);
}

/// <summary>A field of the request, by the name the page gives it, and the calls it appears in.</summary>
public sealed record FieldTraffic(string Name, int Calls)
{
    /// <summary>The calls of the operation this field appears in, zero when none carried it.</summary>
    public static FieldTraffic Of(DescribedField field, ObservedOperationTraffic observed) =>
        new(field.Name, observed.Fields.FirstOrDefault(counted => counted.Field == field.Name)?.Calls ?? 0);
}
