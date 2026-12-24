namespace Foundry.Domain.SharedKernel;

/// <summary>
/// A partner company the portal may be opened to (FR-601, FR-603, P6.1), named by a slug of lower-case letters, digits and
/// hyphens (<c>lumen-bank</c>), as the platform declares it: the identity of its people names it in their groups as
/// <c>partner:&lt;slug&gt;</c>, and its view of the catalogue is the document <c>partenaire:&lt;slug&gt;</c>. Fixed for the time
/// of a partnership, whatever the name or the address of the portal become. A company declared again after its withdrawal takes
/// the same slug and is another company all the same: <see cref="Text"/>, which every record of it carries, also names the
/// withdrawal it follows, so that nothing kept of the former partnership is read as its own. Shared kernel: the rights of the
/// user (<c>IUserAuthorization</c>) read it from their identity.
/// </summary>
public sealed record PartnerCompanyId
{
    /// <summary>The reason given when a text is no partner company.</summary>
    public const string NotAPartnerCompany = "not-a-partner-company";

    /// <summary>The prefix of the group that names, in the identity of a partner's person, the company they belong to.</summary>
    public const string GroupPrefix = "partner:";

    /// <summary>What separates the slug from the withdrawal it follows; no slug holds it.</summary>
    private const char Following = '~';

    /// <summary>The company of this slug, in the first partnership under it.</summary>
    public PartnerCompanyId(string value)
        : this(value, null)
    {
    }

    /// <summary>The company of this slug, in the partnership that follows this withdrawal; the first one without.</summary>
    public PartnerCompanyId(string value, Guid? after)
    {
        Value = IsPartnerCompany(value) ? value : throw new ArgumentException(NotAPartnerCompany, nameof(value));
        After = after;
    }

    /// <summary>The slug, which names the company to its people and in the addresses of Foundry.</summary>
    public string Value { get; }

    /// <summary>The withdrawal this partnership follows; none for the first one.</summary>
    public Guid? After { get; }

    /// <summary>The group of the identity of a person of this company: <c>partner:lumen-bank</c>.</summary>
    public string Group => GroupPrefix + Value;

    /// <summary>What a record of this very partnership carries: the slug alone for the first one.</summary>
    public string Text => After is { } withdrawal ? $"{Value}{Following}{withdrawal:N}" : Value;

    public static bool IsPartnerCompany(string? text) => Slug.IsSlug(text);

    /// <summary>The partnership a record carries, as <see cref="Text"/> writes it; none for any other text.</summary>
    public static PartnerCompanyId? Read(string? text) => text?.Split(Following) switch
    {
        [var slug] when IsPartnerCompany(slug) => new PartnerCompanyId(slug),
        [var slug, var after] when IsPartnerCompany(slug) && Guid.TryParseExact(after, "N", out var withdrawal) => new PartnerCompanyId(slug, withdrawal),
        _ => null,
    };
}
