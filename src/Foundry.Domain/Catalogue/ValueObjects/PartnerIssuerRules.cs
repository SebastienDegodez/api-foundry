namespace Foundry.Domain.Catalogue;

/// <summary>
/// Which issuers may federate a partner company (FR-603, principle 7): never an internal issuer, whose people would then be
/// taken for a partner's; and <c>https</c> only, unless the platform is a test one on a network of its own.
/// </summary>
public sealed class PartnerIssuerRules
{
    private readonly HashSet<PartnerIssuer> internalIssuers;
    private readonly bool plainHttp;

    public PartnerIssuerRules(IEnumerable<PartnerIssuer> internalIssuers, bool plainHttp)
    {
        this.internalIssuers = [.. internalIssuers];
        this.plainHttp = plainHttp;
    }

    /// <summary>
    /// Admits this issuer: refused with <see cref="PartnerIssuerReservedException"/> when it is internal, and with
    /// <see cref="PartnerIssuerUnreadableException"/> when it is not reached by <c>https</c>.
    /// </summary>
    public void Admit(PartnerIssuer issuer)
    {
        if (internalIssuers.Contains(issuer))
        {
            throw new PartnerIssuerReservedException();
        }

        if (!issuer.IsSecure && !plainHttp)
        {
            throw new PartnerIssuerUnreadableException();
        }
    }
}
