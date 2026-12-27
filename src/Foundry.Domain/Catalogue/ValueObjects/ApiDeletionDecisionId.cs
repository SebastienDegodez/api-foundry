namespace Foundry.Domain.Catalogue;

/// <summary>The identifier of one deletion or restoration, given by the entry point: the journal keeps it once.</summary>
public sealed record ApiDeletionDecisionId(Guid Value)
{
    public string Text => Value.ToString();
}
