namespace Foundry.Application.Catalogue;

/// <summary>
/// Refusal: no pass of the projection has read the catalogue yet, so that the APIs open to a partner company cannot be told, nor
/// found again (FR-601): refused with <c>CatalogueNotReadYet</c> (503) rather than leaving them out without a word.
/// </summary>
public sealed class CatalogueNotReadYetException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "CatalogueNotReadYet";
}
