using System.Security.Claims;
using Foundry.Domain.Catalogue;
using Foundry.Infrastructure.Security;
using Microsoft.Extensions.Configuration;

namespace Foundry.UnitTest.DeclaredPartners;

/// <summary>
/// The issuer of a partner company (FR-603), the one key that ties an identity to its company: two writings of one address
/// are one issuer, two addresses that start alike are two; and which issuers an instance refuses, its own under both names.
/// </summary>
public sealed class PartnerIssuerTest
{
    [Theory]
    [InlineData("https://login.lumenbank.example/realms/A", "https://login.lumenbank.example/realms/A")]
    [InlineData(" https://LOGIN.lumenbank.example:443/realms/A/ ", "https://login.lumenbank.example/realms/A")]
    [InlineData("HTTPS://login.lumenbank.example./", "https://login.lumenbank.example")]
    [InlineData("http://localhost:8080/realms/a", "http://localhost:8080/realms/a")]
    [InlineData("https://login.bücher.example", "https://login.xn--bcher-kva.example")]
    public void Two_writings_of_one_address_are_one_issuer(string text, string written)
    {
        Assert.Equal(written, PartnerIssuer.Of(text).Value);
        Assert.Equal(PartnerIssuer.Of(written), PartnerIssuer.Read(text));
    }

    [Theory]
    [InlineData("https://login.lumenbank.example.attacker.example")]
    [InlineData("https://login.lumenbank.example/other")]
    [InlineData("https://login.lumenbank.example:8443")]
    [InlineData("http://login.lumenbank.example")]
    [InlineData("https://login.lumenbank.exampl")]
    public void An_address_that_only_starts_alike_is_another_issuer(string other) =>
        Assert.NotEqual(PartnerIssuer.Of("https://login.lumenbank.example"), PartnerIssuer.Of(other));

    [Fact]
    public void The_path_keeps_its_case() =>
        Assert.NotEqual(PartnerIssuer.Of("https://login.lumenbank.example/A"), PartnerIssuer.Of("https://login.lumenbank.example/a"));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("login.lumenbank.example")]
    [InlineData("/realms/a")]
    [InlineData("ftp://login.lumenbank.example")]
    [InlineData("https://marc:secret@login.lumenbank.example")]
    [InlineData("https://login.lumenbank.example?tenant=a")]
    [InlineData("https://login.lumenbank.example/#a")]
    [InlineData("https://xn--\u00e9/")]
    public void An_address_of_no_issuer_is_refused_when_declared_and_none_when_read(string? text)
    {
        Assert.Throws<PartnerIssuerUnreadableException>(() => PartnerIssuer.Of(text));
        Assert.Null(PartnerIssuer.Read(text));
    }

    [Theory]
    [InlineData("marc.roy")]
    [InlineData("@lumenbank.example")]
    [InlineData("marc@")]
    [InlineData("marc@roy@lumenbank.example")]
    [InlineData("marc roy@lumenbank.example")]
    [InlineData(null)]
    public void An_administrator_without_an_address_is_refused(string? email) =>
        Assert.Throws<PartnerAdministratorUnreadableException>(() => PartnerAdministrator.Of(email));

    [Theory]
    [InlineData("Lumen Bank", "lumen-bank")]
    [InlineData("  Crédit  Orion & Fils ", "credit-orion-fils")]
    [InlineData("4 Finance", "4-finance")]
    public void The_slug_of_a_company_is_read_from_its_name(string name, string slug)
    {
        var company = PartnerCompany.Named(name);

        Assert.Equal((slug, name.Trim()), (company.Id.Value, company.Name));
    }

    [Fact]
    public void The_issuer_of_the_instance_is_reserved_under_the_address_Foundry_reaches_and_under_the_name_it_gives_itself()
    {
        var rules = RulesOf([], "https://sso.acme.example");

        Assert.Throws<PartnerIssuerReservedException>(() => rules.Admit(PartnerIssuer.Of("https://login.acme.example/")));
        Assert.Throws<PartnerIssuerReservedException>(() => rules.Admit(PartnerIssuer.Of("https://sso.acme.example")));
        rules.Admit(PartnerIssuer.Of("https://login.acme.example.partner.example"));
    }

    [Theory]
    [InlineData("true", true)]
    [InlineData("false", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void An_issuer_without_https_is_only_admitted_on_a_test_instance(string? setting, bool admitted)
    {
        var refused = Record.Exception(() => RulesOf(new() { ["foundry:partner-issuers:test-network"] = setting }, null).Admit(PartnerIssuer.Of("http://localhost:8080")));

        Assert.Equal(admitted ? null : typeof(PartnerIssuerUnreadableException), refused?.GetType());
    }

    [Fact]
    public void A_test_network_setting_that_is_no_boolean_is_refused_naming_it()
    {
        var refused = Assert.Throws<ArgumentException>(() => RulesOf(new() { ["FOUNDRY_PARTNER_ISSUERS_TEST_NETWORK"] = "maybe" }, null));

        Assert.Contains("foundry.partner-issuers.test-network: maybe is neither true nor false", refused.Message, StringComparison.Ordinal);
    }

    private static PartnerDeclarationRules RulesOf(Dictionary<string, string?> settings, string? administratorIssuer)
    {
        settings["FOUNDRY_OIDC_AUTH_SERVER_URL"] = "https://login.acme.example";
        var administrator = new ClaimsPrincipal(new ClaimsIdentity(administratorIssuer is null ? [] : [new Claim("iss", administratorIssuer)]));
        return new InstancePartnerIssuers(new ConfigurationBuilder().AddInMemoryCollection(settings).Build(), () => administrator).Rules();
    }
}
