namespace Foundry.Domain.Catalogue;

/// <summary>Refusal: the administrator of a partner company is named by an e-mail address (FR-603).</summary>
public sealed class PartnerAdministratorUnreadableException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PartnerAdministratorUnreadable";
}
