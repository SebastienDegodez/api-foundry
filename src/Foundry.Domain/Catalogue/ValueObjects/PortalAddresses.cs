using System.Collections;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The addresses of the portal of a partner company, first-class collection (FR-603): the one it answers at now, then those it
/// had, which lead to it as long as the company is a partner. The one its identifier names is always among them. Two
/// collections of the same addresses in the same order are equal.
/// </summary>
public sealed class PortalAddresses : IEnumerable<PortalAddress>, IEquatable<PortalAddresses>
{
    private readonly IReadOnlyList<PortalAddress> addresses;

    private PortalAddresses(IReadOnlyList<PortalAddress> addresses)
    {
        this.addresses = addresses;
    }

    /// <summary>The address of a company just declared: the one its identifier names.</summary>
    public static PortalAddresses Of(PartnerCompanyId company) => new([PortalAddress.Of(company.Value)]);

    /// <summary>The address the portal answers at now.</summary>
    public PortalAddress Current => addresses[0];

    /// <summary>These addresses, this one now the current one: a former one may be taken again.</summary>
    public PortalAddresses MovedTo(PortalAddress address) => new([address, .. addresses.Where(known => known != address)]);

    public bool Equals(PortalAddresses? other) => other is not null && addresses.SequenceEqual(other.addresses);

    public override bool Equals(object? obj) => Equals(obj as PortalAddresses);

    public override int GetHashCode() => Current.GetHashCode();

    public IEnumerator<PortalAddress> GetEnumerator() => addresses.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
