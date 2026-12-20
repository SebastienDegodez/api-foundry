namespace Foundry.Domain.Catalogue;

/// <summary>
/// One entry of the journal of the visibility of an API: the visibility it replaces and the new one, who decided it and
/// when. Appended, never rewritten.
/// </summary>
public sealed record VisibilityDecision(VisibilityChange Change, VisibilityTrace Trace)
{
    /// <summary>The visibility this decision gives the API.</summary>
    public ApiVisibility Visibility => Change.To;
}
