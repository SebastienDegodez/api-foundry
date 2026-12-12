namespace Foundry.Application.Design;

/// <summary>
/// Query: the contract / traffic divergences counted of each API by every replica of every team space, in the hours of
/// counts still in the window that starts at <paramref name="OldestKept"/> (FR-102, NFR-02, EP-001-S10).
/// </summary>
public sealed record CountApiDivergencesQuery(DateTimeOffset OldestKept);
