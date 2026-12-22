using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// A partner company as the platform declares it (FR-601, FR-603): its slug and the name its people and the owner teams read
/// (« Lumen Bank »). An administrator of the instance declares it (<see cref="PartnerDeclaration"/>), or the platform seeds it as test data.
/// </summary>
public sealed record PartnerCompany
{
    public PartnerCompany(PartnerCompanyId id, string name)
    {
        Id = id;
        Name = string.IsNullOrWhiteSpace(name) ? throw new ArgumentException("A partner company has a name", nameof(name)) : name.Trim();
    }

    /// <summary>
    /// The company of this name, its slug read from it: « Lumen Bank » is <c>lumen-bank</c>, « Crédit Orion » is
    /// <c>credit-orion</c>. Refused with <see cref="PartnerCompanyNameUnreadableException"/> when no slug can be read from it.
    /// </summary>
    public static PartnerCompany Named(string? name) =>
        SlugOf(name ?? string.Empty) is { Length: > 0 } slug ? new PartnerCompany(new PartnerCompanyId(slug), name!) : throw new PartnerCompanyNameUnreadableException();

    public PartnerCompanyId Id { get; }

    public string Name { get; }

    /// <summary>The letters and the digits of the name, without accent and in lower case, its words joined by hyphens.</summary>
    private static string SlugOf(string name) => string.Join('-', Words(Unaccented.Of(name)).Split(' ', StringSplitOptions.RemoveEmptyEntries));

    private static string Words(string name) => string.Concat(name.Select(character => char.IsAsciiLetterOrDigit(character) ? char.ToLowerInvariant(character) : ' '));
}
