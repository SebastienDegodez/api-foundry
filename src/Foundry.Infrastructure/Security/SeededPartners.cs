using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Settings;
using Microsoft.Extensions.Configuration;

namespace Foundry.Infrastructure.Security;

/// <summary>
/// The partner companies the platform seeds as test data (FR-603, Q2), before their declaration by the platform engineer
/// (EP-006-S16) and never in production before EP-006-S18: <c>foundry.partners</c> (<c>FOUNDRY_PARTNERS</c>) lists their
/// slugs, comma separated, and each one names <c>foundry.partner.&lt;slug&gt;.name</c>, the name its people and the owner
/// teams read, and <c>foundry.partner.&lt;slug&gt;.issuer</c>, the OIDC issuer that federates its identities, distinct from
/// the internal issuer (<c>FOUNDRY_OIDC_AUTH_SERVER_URL</c>) and from every other company's. A slug that is no slug, a
/// company without name or issuer, or an issuer named twice stops the start, naming the setting.
/// </summary>
internal static class SeededPartners
{
    /// <summary>The setting listing the slugs of the partner companies seeded.</summary>
    internal const string Setting = "foundry.partners";

    private const string InternalIssuer = "FOUNDRY_OIDC_AUTH_SERVER_URL";

    /// <summary>The companies seeded, each with its issuer, in the order listed; none when the setting is absent.</summary>
    internal static IReadOnlyList<SeededPartner> Of(IConfiguration configuration)
    {
        var slugs = (FoundrySettings.Text(configuration, Setting) ?? string.Empty)
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var seeded = slugs.Distinct(StringComparer.Ordinal).Select(slug => PartnerOf(configuration, slug)).ToList();
        var issuers = seeded.Select(partner => partner.Issuer).Append(Trimmed(configuration[InternalIssuer]))
            .OfType<string>().GroupBy(issuer => issuer, StringComparer.Ordinal).FirstOrDefault(named => named.Count() > 1);
        return issuers is null ? seeded : throw new ArgumentException($"{Setting}: the issuer {issuers.Key} is named twice", nameof(configuration));
    }

    private static SeededPartner PartnerOf(IConfiguration configuration, string slug)
    {
        if (!PartnerCompanyId.IsPartnerCompany(slug))
        {
            throw new ArgumentException($"{Setting}: {slug} is no partner company slug", nameof(configuration));
        }

        var name = Required(configuration, $"foundry.partner.{slug}.name");
        var issuer = Required(configuration, $"foundry.partner.{slug}.issuer");
        return new SeededPartner(new PartnerCompany(new PartnerCompanyId(slug), name), issuer.TrimEnd('/'));
    }

    private static string Required(IConfiguration configuration, string setting) =>
        Trimmed(FoundrySettings.Text(configuration, setting)) ?? throw new ArgumentException($"{setting} is missing", nameof(configuration));

    private static string? Trimmed(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim().TrimEnd('/');
}

/// <summary>A partner company seeded and the OIDC issuer that federates its identities.</summary>
internal sealed record SeededPartner(PartnerCompany Company, string Issuer);
