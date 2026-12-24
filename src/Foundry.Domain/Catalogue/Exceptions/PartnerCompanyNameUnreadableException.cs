namespace Foundry.Domain.Catalogue;

/// <summary>Refusal: a partner company has a name with a letter or a digit, which names its portal, of 100 characters at most and none that nobody sees (FR-603).</summary>
public sealed class PartnerCompanyNameUnreadableException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PartnerCompanyNameUnreadable";
}
