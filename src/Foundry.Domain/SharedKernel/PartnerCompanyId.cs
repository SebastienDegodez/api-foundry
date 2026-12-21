namespace Foundry.Domain.SharedKernel;

/// <summary>
/// A partner company the portal may be opened to (FR-601, FR-603, P6.1), named by a slug of lower-case letters, digits and
/// hyphens (<c>lumen-bank</c>), as the platform declares it: the identity of its people names it in their groups as
/// <c>partner:&lt;slug&gt;</c>, and its view of the catalogue is the document <c>partenaire:&lt;slug&gt;</c>. Shared kernel: the
/// rights of the user (<c>IUserAuthorization</c>) read it from their identity.
/// </summary>
public sealed record PartnerCompanyId
{
    /// <summary>The reason given when a text is no partner company.</summary>
    public const string NotAPartnerCompany = "not-a-partner-company";

    /// <summary>The prefix of the group that names, in the identity of a partner's person, the company they belong to.</summary>
    public const string GroupPrefix = "partner:";

    public PartnerCompanyId(string value)
    {
        Value = IsPartnerCompany(value) ? value : throw new ArgumentException(NotAPartnerCompany, nameof(value));
    }

    public string Value { get; }

    /// <summary>The group of the identity of a person of this company: <c>partner:lumen-bank</c>.</summary>
    public string Group => GroupPrefix + Value;

    public static bool IsPartnerCompany(string? text) => Slug.IsSlug(text);
}
