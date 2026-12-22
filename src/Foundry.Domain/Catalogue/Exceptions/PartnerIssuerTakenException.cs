namespace Foundry.Domain.Catalogue;

/// <summary>Refusal: the issuer already federates the people of another partner company (FR-603, Q2): one issuer, one company.</summary>
public sealed class PartnerIssuerTakenException(string company) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PartnerIssuerTaken";

    /// <summary>The name of the company the issuer already federates.</summary>
    public string Company { get; } = company;
}
