namespace Foundry.Domain.Design;

/// <summary>
/// Where a path pattern stands: proposed by <c>path.naming v2</c>, confirmed by a person, or corrected by a person
/// (E2.12).
/// </summary>
public enum PatternStatus
{
    Proposed,
    Confirmed,
    Corrected,
}
