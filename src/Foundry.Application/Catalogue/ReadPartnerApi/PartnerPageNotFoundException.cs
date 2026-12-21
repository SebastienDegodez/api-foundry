namespace Foundry.Application.Catalogue;

/// <summary>
/// Refusal: no page at this address of the « Portail partenaires » (NFR-07, Q5): the API does not exist, or it is not open
/// to the caller's company. Both answer the same, « Page introuvable », and the refusal carries nothing, not even the name
/// asked, so that a partner can neither guess nor enumerate an API not open to them.
/// </summary>
public sealed class PartnerPageNotFoundException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PageNotFound";
}
