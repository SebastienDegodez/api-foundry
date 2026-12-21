namespace Foundry.Domain.Catalogue;

/// <summary>
/// The identifier of one decision opening or closing an API to a partner company (FR-601), given by the entry point: the
/// journal keeps it once, so that the same decision sent twice is traced once.
/// </summary>
public sealed record PartnerDecisionId(Guid Value)
{
    public string Text => Value.ToString("N");
}
