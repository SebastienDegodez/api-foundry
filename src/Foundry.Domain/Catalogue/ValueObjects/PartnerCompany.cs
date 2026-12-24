using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// A partner company as the platform declares it (FR-601, FR-603): its identifier, which never changes, and its portal, whose
/// name its people and the owner teams read (« Lumen Bank ») and whose address may change (<see cref="PartnerPortal"/>). An
/// administrator of the instance declares it (<see cref="PartnerDeclaration"/>), or the platform seeds it as test data.
/// </summary>
public sealed record PartnerCompany(PartnerCompanyId Id, PartnerPortal Portal)
{
    /// <summary>The company of this name, its portal at the address its identifier names.</summary>
    public PartnerCompany(PartnerCompanyId id, string name)
        : this(id, new PartnerPortal(name, PortalAddresses.Of(id)))
    {
    }

    public string Name => Portal.Name;

    /// <summary>
    /// The company of this identifier under this name, its portal at this address, that of its identifier leading to it; refused
    /// with <see cref="PartnerCompanyNameUnreadableException"/> when no slug can be read from the name.
    /// </summary>
    public static PartnerCompany At(PartnerCompanyId id, string? name, PortalAddress address) =>
        new(id, new PartnerPortal(id.Value, PortalAddresses.Of(id)).Renamed(name).MovedTo(address));

    /// <summary>
    /// The company of this name, its slug read from it: « Lumen Bank » is <c>lumen-bank</c>, « Crédit Orion » is
    /// <c>credit-orion</c>. Refused with <see cref="PartnerCompanyNameUnreadableException"/> when no slug can be read from it.
    /// </summary>
    public static PartnerCompany Named(string? name) => new(new PartnerCompanyId(PartnerPortal.SlugOf(name)), name!);
}
