namespace Foundry.Domain.Catalogue;

/// <summary>
/// The identifier of one declaration of a partner company (FR-603), given by the entry point: the store keeps it once, so
/// that the same declaration sent twice is traced once.
/// </summary>
public sealed record PartnerDeclarationId(Guid Value)
{
    public string Text => Value.ToString("N");
}
