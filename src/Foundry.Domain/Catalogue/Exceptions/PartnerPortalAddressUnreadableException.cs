namespace Foundry.Domain.Catalogue;

/// <summary>Refusal: the address given to the portal of a partner company is no slug: lower-case letters, digits and hyphens (FR-603).</summary>
public sealed class PartnerPortalAddressUnreadableException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PartnerPortalAddressUnreadable";
}
