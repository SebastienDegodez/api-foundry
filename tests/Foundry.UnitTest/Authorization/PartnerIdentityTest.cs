using System.Security.Claims;
using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.UnitTest.Authorization;

/// <summary>
/// The identity of a person of a partner company (FR-603, NFR-07), as <see cref="UserAuthorizationModule"/> composes the
/// rights from the partner companies seeded (<c>foundry.partners</c>, Q2): an identity whose issuer is a company's federated
/// issuer is a partner's, never a member of an internal team nor an administrator whatever its groups, and belongs to the
/// company when its groups name it; any other identity is internal. A seeding that cannot be read stops the start.
/// </summary>
public sealed class PartnerIdentityTest
{
    private const string LumenIssuer = "https://sso.lumen-bank.example/realms/lumen-bank";

    private static readonly Dictionary<string, string?> Seeded = new()
    {
        ["foundry:partners"] = "lumen-bank",
        ["foundry:partner:lumen-bank:name"] = "Lumen Bank",
        ["FOUNDRY_PARTNER_LUMEN_BANK_ISSUER"] = LumenIssuer + "/",
        ["FOUNDRY_OIDC_AUTH_SERVER_URL"] = "https://sso.acme.example/realms/foundry",
    };

    [Theory]
    [InlineData(LumenIssuer)]
    [InlineData(LumenIssuer + "/")]
    public void A_person_of_the_federated_issuer_belongs_to_their_company_and_to_no_internal_team(string issuer)
    {
        var lea = Of(issuer, "partner:lumen-bank", "payments-team", "foundry-admins");

        Assert.Equal(new PartnerCompanyId("lumen-bank"), lea.PartnerCompany());
        Assert.Empty(lea.TeamSpaces());
        Assert.Null(lea.ConsentedTeamSpace());
        Assert.Throws<NotATeamSpaceMemberException>(() => lea.RequireTeamMember(new TeamSpaceId("payments-team")));
        Assert.Throws<NotAnAdministratorException>(lea.RequireAdministrator);
        Assert.Throws<NotAnInternalUserException>(lea.RequireInternalUser);
    }

    [Fact]
    public void A_person_of_the_federated_issuer_whose_groups_do_not_name_the_company_belongs_to_none_and_stays_no_internal_user()
    {
        var stranger = Of(LumenIssuer, "partner:orion-credit", "payments-team");

        Assert.Null(stranger.PartnerCompany());
        Assert.Empty(stranger.TeamSpaces());
        Assert.Throws<NotAnInternalUserException>(stranger.RequireInternalUser);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("https://sso.acme.example/realms/foundry")]
    public void Any_other_identity_is_internal_even_when_its_groups_name_a_company(string? issuer)
    {
        var lucas = Of(issuer, "payments-team", "partner:lumen-bank");

        Assert.Null(lucas.PartnerCompany());
        Assert.Equal([new TeamSpaceId("payments-team")], lucas.TeamSpaces());
        lucas.RequireInternalUser();
    }

    [Fact]
    public void The_settings_seed_each_company_with_its_issuer_and_no_administrator_and_none_without_seeding()
    {
        var seeded = Assert.Single(SeededPartners.Of(Configuration(Seeded)));

        Assert.Equal(("lumen-bank", "Lumen Bank", LumenIssuer), (seeded.Declared.Id.Value, seeded.Declared.Company.Name, seeded.Declared.Issuer.Value));
        Assert.True(seeded.IsSeeded);
        Assert.False(seeded.Declared.IsAdministeredBy(null));
        Assert.Empty(SeededPartners.Of(Configuration([])));
    }

    [Theory]
    [InlineData("foundry:partners", "Lumen Bank", "is no partner company slug")]
    [InlineData("foundry:partner:lumen-bank:name", "", "foundry.partner.lumen-bank.name is missing")]
    [InlineData("FOUNDRY_PARTNER_LUMEN_BANK_ISSUER", " ", "foundry.partner.lumen-bank.issuer is missing")]
    [InlineData("FOUNDRY_PARTNER_LUMEN_BANK_ISSUER", "sso.lumen-bank.example", "foundry.partner.lumen-bank.issuer is no address of an issuer")]
    [InlineData("FOUNDRY_OIDC_AUTH_SERVER_URL", LumenIssuer, "is named twice")]
    public void A_seeding_that_cannot_be_read_stops_the_start_naming_the_setting(string setting, string value, string named)
    {
        var settings = new Dictionary<string, string?>(Seeded) { [setting] = value };

        var refused = Assert.Throws<ArgumentException>(() => SeededPartners.Of(Configuration(settings)));

        Assert.Contains(named, refused.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Two_companies_federated_by_the_same_issuer_stop_the_start()
    {
        var settings = new Dictionary<string, string?>(Seeded)
        {
            ["foundry:partners"] = "lumen-bank, orion-credit, lumen-bank",
            ["foundry:partner:orion-credit:name"] = "Orion Credit",
            ["foundry:partner:orion-credit:issuer"] = LumenIssuer,
        };

        Assert.Contains("is named twice", Assert.Throws<ArgumentException>(() => SeededPartners.Of(Configuration(settings))).Message, StringComparison.Ordinal);
    }

    private static IConfiguration Configuration(Dictionary<string, string?> settings) => new ConfigurationBuilder().AddInMemoryCollection(settings).Build();

    private static IUserAuthorization Of(string? issuer, params string[] groups)
    {
        var claims = groups.Select(group => new Claim(ClaimsUserAuthorization.GroupsClaim, group))
            .Concat(issuer is null ? [] : [new Claim(ClaimsUserAuthorization.IssuerClaim, issuer)]);
        var user = new ClaimsPrincipal(new ClaimsIdentity(claims, "test"));
        return new ServiceCollection().AddUserAuthorizationModule(Configuration(Seeded), _ => user, _ => PartnerCompanies.Of(SeededPartners.Of(Configuration(Seeded)))).BuildServiceProvider().GetRequiredService<IUserAuthorization>();
    }
}
