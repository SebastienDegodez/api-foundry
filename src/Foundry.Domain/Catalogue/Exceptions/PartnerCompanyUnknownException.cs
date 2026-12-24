namespace Foundry.Domain.Catalogue;

/// <summary>Refusal: no partner company the platform knows has this slug, to open an API to (FR-601, Q2), to change or to withdraw (FR-603).</summary>
public sealed class PartnerCompanyUnknownException(string company) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PartnerCompanyUnknown";

    /// <summary>The company as it was named.</summary>
    public string Company { get; } = company;
}
