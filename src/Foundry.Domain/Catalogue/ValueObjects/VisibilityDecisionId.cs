namespace Foundry.Domain.Catalogue;

/// <summary>
/// The identifier of one decision on the visibility of an API, given by the entry point: the journal keeps it once, so that
/// the same decision sent twice is recorded once.
/// </summary>
public sealed record VisibilityDecisionId(Guid Value)
{
    public string Text => Value.ToString("N");
}
