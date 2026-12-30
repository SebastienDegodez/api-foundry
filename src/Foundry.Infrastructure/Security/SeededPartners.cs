using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Toolkit.Settings;
using Microsoft.Extensions.Configuration;

namespace Foundry.Infrastructure.Security;

/// <summary>
/// The partner companies the platform seeds as test data (FR-603, Q2), beside those an administrator declares and never in
/// production before EP-006-S18: <c>foundry.partners</c> (<c>FOUNDRY_PARTNERS</c>) lists their slugs, comma separated, and
/// each one names <c>foundry.partner.&lt;slug&gt;.name</c>, the name its people and the owner teams read, and
/// <c>foundry.partner.&lt;slug&gt;.issuer</c>, the OIDC issuer that federates its identities, distinct from the internal
/// issuer (<c>FOUNDRY_OIDC_AUTH_SERVER_URL</c>) and from every other company's. A slug that is no slug, a company without name
/// or issuer, an issuer that is no address, an <c>http</c> one outside a test network (<see cref="InstancePartnerIssuers.TestNetworkSetting"/>)
/// or an issuer named twice stops the start, naming the setting.
/// </summary>
internal static class SeededPartners
{
    /// <summary>The setting listing the slugs of the partner companies seeded.</summary>
    internal const string Setting = "foundry.partners";

    private const string InternalIssuer = "FOUNDRY_OIDC_AUTH_SERVER_URL";

    /// <summary>The companies seeded, each with its issuer, without administrator nor trace, in the order listed; none when the setting is absent.</summary>
    internal static IReadOnlyList<PartnerDeclaration> Of(IConfiguration configuration)
    {
        var slugs = (FoundrySettings.Text(configuration, Setting) ?? string.Empty)
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var seeded = slugs.Distinct(StringComparer.Ordinal).Select(slug => PartnerOf(configuration, slug)).ToList();
        var twice = seeded.Select(partner => partner.Issuer).Append(PartnerIssuer.Read(configuration[InternalIssuer]))
            .OfType<PartnerIssuer>().GroupBy(issuer => issuer).FirstOrDefault(named => named.Count() > 1);
        return twice is null
            ? [.. seeded.Select(company => new PartnerDeclaration(company, null))]
            : throw new ArgumentException($"{Setting}: the issuer {twice.Key.Value} is named twice", nameof(configuration));
    }

    private static FederatedCompany PartnerOf(IConfiguration configuration, string slug)
    {
        if (!PartnerCompanyId.IsPartnerCompany(slug))
        {
            throw new ArgumentException($"{Setting}: {slug} is no partner company slug", nameof(configuration));
        }

        var name = Required(configuration, $"foundry.partner.{slug}.name");
        var setting = $"foundry.partner.{slug}.issuer";
        var issuer = PartnerIssuer.Read(Required(configuration, setting))
            ?? throw new ArgumentException($"{setting} is no address of an issuer", nameof(configuration));
        if (!issuer.IsSecure && !InstancePartnerIssuers.AllowsTestNetwork(configuration))
        {
            throw new ArgumentException($"{setting} must be https, unless {InstancePartnerIssuers.TestNetworkSetting} is true", nameof(configuration));
        }

        return new FederatedCompany(new PartnerCompany(new PartnerCompanyId(slug), name), new PartnerFederation(issuer, null));
    }

    private static string Required(IConfiguration configuration, string setting) =>
        FoundrySettings.Text(configuration, setting) is { } text && !string.IsNullOrWhiteSpace(text)
            ? text
            : throw new ArgumentException($"{setting} is missing", nameof(configuration));
}
