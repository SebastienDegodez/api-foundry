namespace Foundry.Domain.Catalogue;

/// <summary>Refusal: the issuer declared for a partner company is no <c>https</c> address without credentials, query nor fragment (FR-603).</summary>
public sealed class PartnerIssuerUnreadableException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PartnerIssuerUnreadable";
}
