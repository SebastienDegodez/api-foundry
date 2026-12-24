namespace Foundry.Domain.Catalogue;

/// <summary>Refusal: a file to import is not the one of an exported partner company, or was damaged since (FR-603). Nothing of it is told.</summary>
public sealed class PartnerFileUnreadableException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PartnerFileUnreadable";
}
