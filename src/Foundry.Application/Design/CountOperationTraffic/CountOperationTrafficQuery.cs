namespace Foundry.Application.Design;

/// <summary>
/// Query: the calls of each operation and of each field of its request counted by every replica, in the hours of counts
/// still in the window that starts at <paramref name="OldestKept"/> (FR-103, NFR-02, EP-001-S11).
/// </summary>
public sealed record CountOperationTrafficQuery(DateTimeOffset OldestKept);
