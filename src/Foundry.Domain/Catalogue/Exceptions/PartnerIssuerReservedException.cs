namespace Foundry.Domain.Catalogue;

/// <summary>Refusal: the issuer declared for a partner company is an internal issuer (FR-603, principle 7).</summary>
public sealed class PartnerIssuerReservedException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PartnerIssuerReserved";
}
