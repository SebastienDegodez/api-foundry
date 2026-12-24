namespace Foundry.Domain.Catalogue;

/// <summary>
/// What a partner company may be declared with, whoever types it or whatever file says it (FR-603, principle 7): never an internal
/// issuer, whose people would then be taken for a partner's; <c>https</c> only, unless the platform is a test one on a network of
/// its own; and a name people can read. Asked of a decision to come, never of one the journal keeps: it stays as it was made.
/// </summary>
public sealed class PartnerDeclarationRules
{
    private readonly HashSet<PartnerIssuer> internalIssuers;
    private readonly bool plainHttp;

    public PartnerDeclarationRules(IEnumerable<PartnerIssuer> internalIssuers, bool plainHttp)
    {
        this.internalIssuers = [.. internalIssuers];
        this.plainHttp = plainHttp;
    }

    /// <summary>
    /// Admits what this change gives the company, what it had already staying its own: its name, refused with
    /// <see cref="PartnerCompanyNameUnreadableException"/> when it is not legible (<see cref="PartnerPortal.IsLegible"/>), and its
    /// issuer.
    /// </summary>
    public void Admit(PartnerCompanyChange change)
    {
        if (change.Names && !change.Latest.Portal.IsLegible)
        {
            throw new PartnerCompanyNameUnreadableException();
        }

        if (change.Federates)
        {
            Admit(change.Latest.Issuer);
        }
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
