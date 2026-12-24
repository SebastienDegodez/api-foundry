using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>The address of the portal of a partner company (FR-603), <c>#portal/lumen-bank</c>: a slug, that of the company by default.</summary>
public sealed record PortalAddress
{
    private PortalAddress(string value)
    {
        Value = value;
    }

    public string Value { get; }

    /// <summary>
    /// The address this text names; refused with <see cref="PartnerPortalAddressUnreadableException"/> when it is no slug.
    /// </summary>
    public static PortalAddress Of(string? text) => Read(text?.Trim()) ?? throw new PartnerPortalAddressUnreadableException();

    /// <summary>The address this text names, exactly; none when it is no slug.</summary>
    public static PortalAddress? Read(string? text) => Slug.IsSlug(text) ? new PortalAddress(text!) : null;
}
