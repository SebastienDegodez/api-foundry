using System.Globalization;
using System.Text;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The portal of a partner company (FR-603): the name its people and the owner teams read (« Lumen Bank »), and the addresses it
/// answers at. Two companies never have the same name, read as a slug.
/// </summary>
public sealed record PartnerPortal
{
    /// <summary>The longest name declared: it is read in a line of a table.</summary>
    private const int Longest = 100;

    public PartnerPortal(string name, PortalAddresses addresses)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name.Trim();
        Addresses = addresses;
    }

    public string Name { get; }

    public PortalAddresses Addresses { get; }

    /// <summary>What names the company in a text: its name, and each address of its portal.</summary>
    internal IEnumerable<string> Names() => [Name, .. Addresses.Select(address => address.Value)];

    /// <summary>Whether its name is short enough to be read, and holds no character nobody sees: a control, a line break, a change of the way it is read.</summary>
    public bool IsLegible => Name.Length <= Longest && !Name.EnumerateRunes().Any(IsUnseen);

    /// <summary>
    /// This portal under another name; refused with <see cref="PartnerCompanyNameUnreadableException"/> when no slug can be read
    /// from it, as the declaration refuses it.
    /// </summary>
    public PartnerPortal Renamed(string? name)
    {
        _ = SlugOf(name);
        return new PartnerPortal(name!, Addresses);
    }

    /// <summary>This portal at another address, the former ones leading to it.</summary>
    public PartnerPortal MovedTo(PortalAddress address) => new(Name, Addresses.MovedTo(address));

    /// <summary>Whether another portal has the same name, whatever its case, its accents and its punctuation.</summary>
    public bool IsNamedAs(PartnerPortal other) => WrittenAsSlug(Name) == WrittenAsSlug(other.Name);

    /// <summary>
    /// The letters and the digits of the name, without accent and in lower case, its words joined by hyphens; refused with
    /// <see cref="PartnerCompanyNameUnreadableException"/> when it has none.
    /// </summary>
    internal static string SlugOf(string? name) =>
        WrittenAsSlug(name ?? string.Empty) is { Length: > 0 } slug ? slug : throw new PartnerCompanyNameUnreadableException();

    private static bool IsUnseen(Rune character) => Rune.GetUnicodeCategory(character) is
        UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator;

    private static string WrittenAsSlug(string name) => string.Join('-', Words(Unaccented.Of(name)).Split(' ', StringSplitOptions.RemoveEmptyEntries));

    private static string Words(string name) => string.Concat(name.Select(character => char.IsAsciiLetterOrDigit(character) ? char.ToLowerInvariant(character) : ' '));
}
