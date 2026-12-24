namespace Foundry.Domain.Catalogue;

/// <summary>Refusal: the settings of the platform seed this partner company: it is changed and withdrawn there, never in the Administration (FR-603).</summary>
public sealed class PartnerCompanySeededException(string company) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PartnerCompanySeeded";

    /// <summary>The name of the company.</summary>
    public string Company { get; } = company;
}
