namespace Foundry.Application.Catalogue;

/// <summary>Refusal: an API is opened or closed to a partner company the platform declares alone (FR-601, Q2); this one it does not.</summary>
public sealed class PartnerCompanyUnknownException(string company) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PartnerCompanyUnknown";

    /// <summary>The company as it was named.</summary>
    public string Company { get; } = company;
}
