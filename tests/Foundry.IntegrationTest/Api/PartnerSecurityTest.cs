using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Foundry.Api.Security;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// What the provider of a partner company, its people or a stranger could try against the instance (FR-603, NFR-07, principle
/// 7), against providers the test holds whole (<see cref="PartnerIdentityProvider"/>): <c>acme</c>, the internal issuer, whose
/// person administers the instance; <c>lumen</c>, whose Marc carries the internal groups <c>foundry-admins</c> and
/// <c>payments-team</c>; <c>norda</c>, another partner. Whatever is tried, an identity of a partner is never an internal one.
/// </summary>
public sealed class PartnerSecurityTest : IAsyncLifetime
{
    private const string Companies = "/api/admin/partner-companies";
    private const string Catalogue = "/api/partner/catalogue";
    private const string LumenLogin = "/bff/partners/lumen-bank/login";

    private static readonly string[] InternalGroups = ["foundry-admins", "payments-team"];
    private static readonly string[] NordaGroups = ["partner:norda-bank"];
    private static readonly RSA Key = RSA.Create(2048);

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-partner-security-").FullName;
    private PartnerIdentityProvider acme = null!;
    private PartnerIdentityProvider lumen = null!;
    private PartnerIdentityProvider norda = null!;

    public async ValueTask InitializeAsync()
    {
        acme = await PartnerIdentityProvider.StartAsync(new() { ["sub"] = "nadia", ["preferred_username"] = "Nadia", ["client_id"] = "microcks-foundry", ["groups"] = InternalGroups, ["foundry_partner"] = "partner:lumen-bank" });
        lumen = await PartnerIdentityProvider.StartAsync(Marc);
        norda = await PartnerIdentityProvider.StartAsync(new() { ["sub"] = "ana", ["preferred_username"] = "ana", ["email"] = "ana.silva@nordabank.example", ["groups"] = NordaGroups });
        await File.WriteAllTextAsync(Path.Combine(folder, "client.pem"), Key.ExportPkcs8PrivateKeyPem(), Token);
        await File.WriteAllTextAsync(Path.Combine(folder, "cookie.key"), Convert.ToBase64String(RandomNumberGenerator.GetBytes(64)), Token);
    }

    public async ValueTask DisposeAsync()
    {
        await acme.DisposeAsync();
        await lumen.DisposeAsync();
        await norda.DisposeAsync();
        Directory.Delete(folder, recursive: true);
    }

    /// <summary>Marc, whose provider gives him the groups of the instance, and a mark that names no company of his.</summary>
    private static Dictionary<string, object> Marc => new()
    {
        ["sub"] = "marc",
        ["preferred_username"] = "marc",
        ["email"] = "marc.roy@lumenbank.example",
        ["client_id"] = "microcks-foundry",
        ["groups"] = InternalGroups,
        ["foundry_partner"] = "partner:norda-bank",
    };

    // Principle 7: on the very host Marc signed in at, once his company is no longer in the list, his session is over and his
    // token is no token: neither is ever read as an internal administrator's.
    [Theory]
    [InlineData("/api/traffic")]
    [InlineData(Companies)]
    [InlineData("/api/admin/personal-tokens")]
    [InlineData("/api/admin/trusted-forges")]
    [InlineData("/api/admin/trusted-pipelines")]
    [InlineData("/api/admin/personal-token-policy")]
    [InlineData("/api/admin/api-claim-validation")]
    [InlineData("/api/api-claims")]
    [InlineData("/api/admin/team-spaces/payments-team/personal-tokens")]
    public async Task The_session_and_the_token_of_a_company_that_left_the_list_answer_401_on_the_same_host(string path)
    {
        using var host = Host();
        await DeclareAsync(host, "Lumen Bank", lumen.Issuer);
        using var marc = await SignedInAsync(host);
        using var agent = Bearer(host, lumen.Bearer());
        Assert.Equal((HttpStatusCode.Forbidden, HttpStatusCode.Forbidden), (await StatusAsync(marc, path), await StatusAsync(agent, path)));

        await File.WriteAllTextAsync(Journal, string.Empty, Token);
        await ReadAgainAsync(host);

        Assert.Equal(HttpStatusCode.Unauthorized, await StatusAsync(marc, path));
        Assert.Equal(HttpStatusCode.Unauthorized, await StatusAsync(agent, path));
        Assert.Equal(HttpStatusCode.NotFound, await StatusAsync(marc, LumenLogin));
    }

    // Nobody asks for a company this host does not know: the list is read again once it is a minute old, and the company taken
    // off it on another replica has neither session nor token any more.
    [Fact]
    public async Task A_company_that_left_the_list_is_refused_within_a_minute_without_anything_else_being_asked()
    {
        var clock = new FakeTimeProvider(DateTimeOffset.UtcNow);
        using var host = Host(clock);
        await DeclareAsync(host, "Lumen Bank", lumen.Issuer);
        using var marc = await SignedInAsync(host);
        using var agent = Bearer(host, lumen.Bearer());
        await File.WriteAllTextAsync(Journal, string.Empty, Token);

        clock.Advance(TimeSpan.FromSeconds(59));
        var before = (await StatusAsync(agent, Catalogue), await StatusAsync(marc, Catalogue));
        clock.Advance(TimeSpan.FromSeconds(1));

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), before);
        Assert.Equal(HttpStatusCode.Unauthorized, await StatusAsync(agent, Catalogue));
        Assert.Equal(HttpStatusCode.Unauthorized, await StatusAsync(marc, Catalogue));
    }

    // The same company declared again by another issuer is welcomed at that one, never at the provider it left.
    [Fact]
    public async Task A_company_declared_again_by_another_issuer_signs_in_at_the_new_one_and_the_former_sessions_are_over()
    {
        using var host = Host();
        await DeclareAsync(host, "Lumen Bank", lumen.Issuer);
        using var marc = await SignedInAsync(host);
        await File.WriteAllTextAsync(Journal, (await File.ReadAllTextAsync(Journal, Token)).Replace(lumen.Issuer, norda.Issuer, StringComparison.Ordinal), Token);
        await ReadAgainAsync(host);

        var former = await StatusAsync(marc, "/api/traffic");
        using var browser = Browser(host);
        using var login = await browser.GetAsync(LumenLogin, Token);

        Assert.Equal(HttpStatusCode.Unauthorized, former);
        Assert.StartsWith(norda.Issuer + "/authorize", login.Headers.Location!.ToString(), StringComparison.Ordinal);
    }

    // The folder of the declarations gone (a volume not mounted) is no list without company: Marc stays a partner, and his
    // session is his again once the folder is back.
    [Fact]
    public async Task The_declarations_gone_with_their_volume_keep_the_partners_known_and_their_sessions()
    {
        using var host = Host();
        await DeclareAsync(host, "Lumen Bank", lumen.Issuer);
        using var marc = await SignedInAsync(host);

        File.Move(Journal, Journal + ".away");
        await ReadAgainAsync(host);
        var meanwhile = await StatusAsync(marc, "/api/traffic");
        File.Move(Journal + ".away", Journal);

        Assert.Equal((HttpStatusCode.Forbidden, HttpStatusCode.OK), (meanwhile, await StatusAsync(marc, Catalogue)));
    }

    // A replica that cannot read the declarations does not know whether the company exists: it says so (503), refuses no one as
    // a stranger (401) and ends no session.
    [Fact]
    public async Task A_replica_whose_storage_fails_for_a_while_answers_503_and_ends_no_session()
    {
        using var first = Host();
        await DeclareAsync(first, "Lumen Bank", lumen.Issuer);
        var (_, cookie) = await SignInAsync(first);
        File.Move(Journal, Journal + ".away");
        File.CreateSymbolicLink(Journal, Journal + ".away");
        using var second = Host();
        using var marc = second.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false, HandleCookies = false });
        marc.DefaultRequestHeaders.Add("Cookie", cookie);

        using var agent = Bearer(second, lumen.Bearer());

        var meanwhile = (await StatusAsync(marc, Catalogue), await StatusAsync(agent, Catalogue));
        using var request = Asked(LumenLogin, null);
        using var unavailable = await agent.SendAsync(request, Token);
        using var stranger = Browser(second);
        using var portal = await stranger.GetAsync("/api/partner/portals/lumen-bank", Token);
        File.Delete(Journal);
        File.Move(Journal + ".away", Journal);

        Assert.Equal((HttpStatusCode.ServiceUnavailable, HttpStatusCode.ServiceUnavailable), meanwhile);
        await AssertUnavailableAsync(unavailable);
        await AssertUnavailableAsync(portal);
        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), (await StatusAsync(marc, Catalogue), await StatusAsync(agent, Catalogue)));
    }

    // The mark of a partner is Foundry's alone: one a token carries is dropped, the internal one's and the partner's.
    [Fact]
    public async Task A_mark_a_token_carries_makes_neither_an_internal_person_a_partner_nor_a_partner_another_ones()
    {
        using var host = Host();
        await DeclareAsync(host, "Lumen Bank", lumen.Issuer);
        await DeclareAsync(host, "Norda Bank", norda.Issuer);
        using var nadia = Bearer(host, acme.Bearer());
        using var agent = Bearer(host, lumen.Bearer());
        using var marc = await SignedInAsync(host);

        Assert.Equal(HttpStatusCode.OK, await StatusAsync(nadia, "/api/traffic"));
        Assert.Contains("\"company\":\"lumen-bank\"", await TextAsync(agent, Catalogue), StringComparison.Ordinal);
        Assert.Contains("\"company\":\"lumen-bank\"", await TextAsync(marc, Catalogue), StringComparison.Ordinal);
    }

    // The mark and the issuer hold when the session is renewed too.
    [Fact]
    public async Task A_session_renewed_at_the_provider_of_the_partner_stays_a_partners()
    {
        var clock = new FakeTimeProvider(DateTimeOffset.UtcNow);
        using var host = Host(clock);
        await DeclareAsync(host, "Lumen Bank", lumen.Issuer);
        using var marc = await SignedInAsync(host);
        clock.Advance(TimeSpan.FromHours(1));

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.Forbidden), (await StatusAsync(marc, Catalogue), await StatusAsync(marc, "/api/traffic")));
        Assert.Equal(2, lumen.Exchanges);
    }

    [Theory]
    [InlineData("a.b.c")]
    [InlineData("..")]
    [InlineData("e30.e30.e30")]
    [InlineData("W10.W10.W10")]
    [InlineData("eyJhbGciOiJSUzI1NiJ9.eyJpc3MiOjV9.eA")]
    [InlineData("eyJhbGciOiJSUzI1NiJ9.eyJpc3MiOlsieCJdfQ.eA")]
    [InlineData("eyJhbGciOiJSUzI1NiJ9.eyJpc3MiOiJodHRwOi8vYS4uYi8ifQ.eA")]
    [InlineData("eyJhbGciOiJSUzI1NiJ9.eyJpc3MiOiJodHRwczovL3huLS1cdTAwZTkvIn0.eA")]
    [InlineData("a.b.c.d.e")]
    public async Task A_bearer_token_that_cannot_be_read_answers_401(string token)
    {
        using var host = Host();
        using var stranger = Bearer(host, token);

        Assert.Equal(HttpStatusCode.Unauthorized, await StatusAsync(stranger, "/api/traffic"));
    }

    // Issuer confusion: the keys of a provider sign for its own issuer alone.
    [Fact]
    public async Task A_token_norda_signs_in_the_name_of_lumen_or_of_the_instance_answers_401()
    {
        using var host = Host();
        await DeclareAsync(host, "Lumen Bank", lumen.Issuer);
        await DeclareAsync(host, "Norda Bank", norda.Issuer);
        using var genuine = Bearer(host, norda.Bearer());
        using var asLumen = Bearer(host, norda.Bearer(lumen.Issuer));
        using var asAcme = Bearer(host, norda.Bearer(acme.Issuer));

        Assert.Equal(HttpStatusCode.OK, await StatusAsync(genuine, Catalogue));
        Assert.Equal((HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized), (await StatusAsync(asLumen, Catalogue), await StatusAsync(asAcme, "/api/traffic")));
    }

    // Provider mix-up: an answer to the sign-in started at Lumen is no answer at the address of Norda.
    [Fact]
    public async Task The_state_of_a_sign_in_at_lumen_is_refused_at_the_callback_of_norda()
    {
        using var host = Host();
        await DeclareAsync(host, "Lumen Bank", lumen.Issuer);
        await DeclareAsync(host, "Norda Bank", norda.Issuer);
        using var browser = Browser(host);

        using var back = await PartnerIdentityProvider.SignInAsync(browser, LumenLogin, "/bff/partners/norda-bank/callback");

        Assert.Equal("/?login_error=access_denied#portal/norda-bank", back.Headers.Location!.OriginalString);
        Assert.Equal(HttpStatusCode.Unauthorized, await StatusAsync(browser, Catalogue));
        Assert.Equal((0, 0), (lumen.Exchanges, norda.Exchanges));
    }

    // An open redirection: a browser drops the tabs and the line ends of an address, and reads « \ » as « / ».
    [Theory]
    [InlineData("/%09/evil.example/")]
    [InlineData("/%0A/evil.example/")]
    [InlineData("/%0D%0A/evil.example/")]
    [InlineData("%09//evil.example/")]
    [InlineData("/portail%00")]
    [InlineData("//evil.example/")]
    [InlineData("/%5Cevil.example/")]
    [InlineData("https://evil.example/")]
    [InlineData("/caf%C3%A9")]
    [InlineData("/a%20b")]
    [InlineData("/a%7F")]
    public async Task A_sign_in_comes_back_to_no_address_a_browser_reads_as_another_hosts(string returnUrl)
    {
        using var host = Host(("foundry:partners", "lumen-bank"), ("foundry:partner:lumen-bank:name", "Lumen Bank"), ("foundry:partner:lumen-bank:issuer", lumen.Issuer));
        using var browser = Browser(host);

        Assert.Equal(HttpStatusCode.BadRequest, await StatusAsync(browser, "/bff/login?returnUrl=" + returnUrl));
        Assert.Equal(HttpStatusCode.BadRequest, await StatusAsync(browser, LumenLogin + "?returnUrl=" + returnUrl));
    }

    // A provider that gives no refresh token is never asked again: the session ends eight hours after the sign-in, however used.
    [Fact]
    public async Task A_session_its_provider_never_renews_ends_eight_hours_after_the_sign_in()
    {
        await using var once = await PartnerIdentityProvider.StartAsync(Marc, refreshes: false);
        var clock = new FakeTimeProvider(DateTimeOffset.UtcNow);
        using var host = Host(clock);
        await DeclareAsync(host, "Lumen Bank", once.Issuer);
        using var marc = await SignedInAsync(host);

        clock.Advance(TimeSpan.FromHours(7));
        var before = await StatusAsync(marc, Catalogue);
        clock.Advance(TimeSpan.FromHours(1) + TimeSpan.FromMinutes(1));

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.Unauthorized), (before, await StatusAsync(marc, Catalogue)));
    }

    // A provider that does not answer for now neither confirms nor refuses the session: it outlives the outage. One that
    // refuses the renewal ends it.
    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable, HttpStatusCode.ServiceUnavailable, HttpStatusCode.OK)]
    [InlineData(HttpStatusCode.TooManyRequests, HttpStatusCode.ServiceUnavailable, HttpStatusCode.OK)]
    [InlineData(HttpStatusCode.BadRequest, HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized)]
    public async Task A_session_outlives_a_provider_out_of_service_and_ends_with_one_that_refuses_it(HttpStatusCode provider, HttpStatusCode meanwhile, HttpStatusCode after)
    {
        await using var issuer = await PartnerIdentityProvider.StartAsync(Marc, expiresIn: 60);
        var clock = new FakeTimeProvider(DateTimeOffset.UtcNow);
        using var host = Host(clock);
        await DeclareAsync(host, "Lumen Bank", issuer.Issuer);
        using var marc = await SignedInAsync(host);

        issuer.Refusing = provider;
        clock.Advance(TimeSpan.FromMinutes(1));
        var during = await StatusAsync(marc, Catalogue);
        issuer.Refusing = null;

        Assert.Equal((meanwhile, after), (during, await StatusAsync(marc, Catalogue)));
    }

    [Fact]
    public async Task A_session_outlives_a_provider_that_answers_a_page_in_place_of_tokens()
    {
        await using var issuer = await PartnerIdentityProvider.StartAsync(Marc, expiresIn: 60);
        var clock = new FakeTimeProvider(DateTimeOffset.UtcNow);
        using var host = Host(clock);
        await DeclareAsync(host, "Lumen Bank", issuer.Issuer);
        using var marc = await SignedInAsync(host);

        issuer.AnswersAPage = true;
        clock.Advance(TimeSpan.FromMinutes(1));
        var during = await StatusAsync(marc, Catalogue);
        issuer.AnswersAPage = false;

        Assert.Equal((HttpStatusCode.ServiceUnavailable, HttpStatusCode.OK), (during, await StatusAsync(marc, Catalogue)));
    }

    // A replica that never read the provider's discovery document cannot send her there, nor to a provider that names no
    // sign-out: she leaves Foundry all the same.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task She_signs_out_of_foundry_when_her_provider_is_down_or_has_no_sign_out(bool down)
    {
        using var host = Host();
        using var browser = Browser(host);
        using var back = await PartnerIdentityProvider.SignInAsync(browser, "/bff/login");
        using var user = await browser.SendAsync(Asked("/bff/user", null), Token);
        var logoutUrl = (await user.Content.ReadFromJsonAsync<JsonElement>(Token)).GetProperty("logoutUrl").GetString()!;

        acme.Down = down;
        host.Services.GetRequiredService<IOptionsMonitorCache<OpenIdConnectOptions>>().TryRemove(BrowserSession.SignInScheme);
        using var signedOut = await browser.PostAsync(logoutUrl, null, Token);

        Assert.Equal((HttpStatusCode.Redirect, "/"), (signedOut.StatusCode, signedOut.Headers.Location?.OriginalString));
        Assert.Equal(HttpStatusCode.Unauthorized, await StatusAsync(browser, "/bff/user"));
    }

    // However long a provider says its token lives, it is asked again half a minute before the end of a minute at the earliest
    // and of an hour at the latest, of five minutes when it does not say: from the sign-in on, then at each renewal.
    [Theory]
    [InlineData(null, 5)]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    [InlineData(600, 10)]
    [InlineData(int.MaxValue, 60)]
    public async Task A_provider_is_asked_again_within_a_minute_and_an_hour_whatever_lifetime_it_announces(int? announced, int minutes)
    {
        await using var provider = await PartnerIdentityProvider.StartAsync(Marc, expiresIn: announced);
        var clock = new FakeTimeProvider(DateTimeOffset.UtcNow);
        using var host = Host(clock);
        await DeclareAsync(host, "Lumen Bank", provider.Issuer);
        using var marc = await SignedInAsync(host);

        for (var asked = 1; asked <= 2; asked++)
        {
            clock.Advance(TimeSpan.FromMinutes(minutes) - TimeSpan.FromSeconds(31));
            Assert.Equal((HttpStatusCode.OK, asked), (await StatusAsync(marc, Catalogue), provider.Exchanges));
            clock.Advance(TimeSpan.FromSeconds(1));
            Assert.Equal((HttpStatusCode.OK, asked + 1), (await StatusAsync(marc, Catalogue), provider.Exchanges));
        }
    }

    // The two addresses anyone may ask name the companies one guess at a time: at most 120 guesses a minute for one client,
    // whatever it says of its own address, and the rest of the API answers it still.
    [Theory]
    [InlineData("/api/partner/portals/lumen-bank")]
    [InlineData(LumenLogin)]
    public async Task A_client_that_asks_the_open_addresses_of_the_portals_too_often_is_told_to_wait(string path)
    {
        using var host = Host(("foundry:partners", "lumen-bank"), ("foundry:partner:lumen-bank:name", "Lumen Bank"), ("foundry:partner:lumen-bank:issuer", lumen.Issuer));
        using var browser = Browser(host);
        browser.DefaultRequestHeaders.AcceptLanguage.ParseAdd("fr");
        for (var asked = 0; asked < 120; asked++)
        {
            Assert.NotEqual(HttpStatusCode.TooManyRequests, await StatusAsync(browser, path, "10.0.0." + asked));
        }

        using var request = Asked(path, "10.0.1.1");
        using var refused = await browser.SendAsync(request, Token);
        var problem = await refused.Content.ReadFromJsonAsync<JsonElement>(Token);

        Assert.Equal((HttpStatusCode.TooManyRequests, "application/problem+json"), (refused.StatusCode, refused.Content.Headers.ContentType!.MediaType));
        Assert.Equal(("TooManyRequests", 429, "trop de demandes : réessayez dans un instant"),
            (problem.GetProperty("reason").GetString(), problem.GetProperty("status").GetInt32(), problem.GetProperty("detail").GetString()));
        Assert.InRange(refused.Headers.RetryAfter!.Delta!.Value, TimeSpan.FromSeconds(1), TimeSpan.FromMinutes(1));
        using var nadia = Bearer(host, acme.Bearer());
        Assert.Equal(HttpStatusCode.OK, await StatusAsync(nadia, "/api/traffic"));
    }

    // The address anyone may ask has the list read once a second at most, and a company just declared here is there at once.
    [Fact]
    public async Task The_address_of_a_portal_answers_on_a_list_read_a_second_ago_at_most()
    {
        const string Portal = "/api/partner/portals/lumen-bank";
        var clock = new FakeTimeProvider(DateTimeOffset.UtcNow);
        using var host = Host(clock);
        using var stranger = Browser(host);
        Assert.Equal(HttpStatusCode.NotFound, await StatusAsync(stranger, Portal));

        await DeclareAsync(host, "Lumen Bank", lumen.Issuer);
        clock.Advance(TimeSpan.FromMilliseconds(1));
        Assert.Equal(HttpStatusCode.OK, await StatusAsync(stranger, Portal));
        await File.WriteAllTextAsync(Journal, string.Empty, Token);
        Assert.Equal(HttpStatusCode.OK, await StatusAsync(stranger, Portal));
        clock.Advance(TimeSpan.FromSeconds(1));

        Assert.Equal(HttpStatusCode.NotFound, await StatusAsync(stranger, Portal));
    }

    // The way back from the provider has its own measure: a flood of guesses never keeps out the people who are signing in, and
    // the way back is no other list of guesses.
    [Theory]
    [InlineData("callback")]
    [InlineData("signed-out")]
    public async Task The_way_back_from_the_provider_is_measured_apart_from_the_addresses_that_name_a_company(string step)
    {
        using var host = Host(("foundry:partners", "lumen-bank"), ("foundry:partner:lumen-bank:name", "Lumen Bank"), ("foundry:partner:lumen-bank:issuer", lumen.Issuer));
        using var browser = Browser(host);
        var wayBack = "/bff/partners/lumen-bank/" + step;
        for (var asked = 0; asked < 120; asked++)
        {
            await StatusAsync(browser, LumenLogin);
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, await StatusAsync(browser, LumenLogin));
        for (var asked = 0; asked < 120; asked++)
        {
            Assert.NotEqual(HttpStatusCode.TooManyRequests, await StatusAsync(browser, wayBack));
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, await StatusAsync(browser, wayBack));
    }

    // Behind a proxy the platform declares (the setting of ASP.NET Core), the client is the one the proxy names, the last one of
    // the header: what the client wrote before it counts for nothing.
    [Fact]
    public async Task Each_client_a_declared_proxy_names_has_its_own_measure()
    {
        using var host = Host(("FORWARDEDHEADERS_ENABLED", "true"));
        using var browser = Browser(host);
        for (var asked = 0; asked < 120; asked++)
        {
            await StatusAsync(browser, "/api/partner/portals/lumen-bank", "203.0.113.7");
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, await StatusAsync(browser, "/api/partner/portals/lumen-bank", "203.0.113.7"));
        Assert.Equal(HttpStatusCode.TooManyRequests, await StatusAsync(browser, "/api/partner/portals/lumen-bank", "198.51.100.1, 203.0.113.7"));
        Assert.Equal(HttpStatusCode.NotFound, await StatusAsync(browser, "/api/partner/portals/lumen-bank", "203.0.113.8"));
    }

    // Behind a proxy nobody declares, every client is that proxy, and one that asks too often keeps every partner out: the log says so, once.
    [Theory]
    [InlineData(true, "false", 1)]
    [InlineData(true, "true", 0)]
    [InlineData(false, "false", 0)]
    public async Task An_instance_that_welcomes_partners_without_trusting_its_proxy_says_so_once(bool welcomes, string trusted, int warnings)
    {
        var companies = new CountedCompanies { Declared = welcomes ? [Company("lumen-bank", lumen.Issuer, seeded: false)] : [] };
        using var host = new SecuredHost(acme.Issuer, folder, [("foundry:catalogue:partner-projection-interval", "PT0S"), ("FORWARDEDHEADERS_ENABLED", trusted)],
            services => services.Replace(ServiceDescriptor.Singleton<IPartnerCompaniesGateway>(companies)));
        var partners = host.Services.GetRequiredService<PartnerProviders>();

        await partners.RefreshAsync(Token);
        await partners.RefreshAsync(Token);

        Assert.True(companies.Reads.Count >= 2);
        Assert.Equal(warnings, host.Warnings.Count(warning => warning.Contains("ASPNETCORE_FORWARDEDHEADERS_ENABLED", StringComparison.Ordinal)));
    }

    // A flood of unknown names is one reading a second, and each name is still answered on a list read after it was asked.
    [Fact]
    public async Task Names_nobody_knows_have_the_companies_read_again_once_a_second_at_most_and_a_new_one_is_found()
    {
        var companies = new CountedCompanies();
        using var host = Host(companies);
        var partners = host.Services.GetRequiredService<PartnerProviders>();

        var unknown = await Task.WhenAll(Enumerable.Range(0, 50).Select(number => partners.FindAsync("entreprise-" + number, Token)));
        companies.Declared = [Company("norda-bank", norda.Issuer, seeded: false)];
        var found = await partners.FindAsync("norda-bank", Token);
        await partners.FindAsync("norda-bank", Token);

        Assert.All(unknown, Assert.Null);
        Assert.Equal(norda.Issuer, found?.Company.Issuer.Value);
        Assert.InRange(companies.Reads.Count, 2, 3);
        Assert.All(companies.Reads.Zip(companies.Reads.Skip(1)), pair => Assert.InRange(pair.Second - pair.First, TimeSpan.FromMilliseconds(950), TimeSpan.MaxValue));
    }

    // The names that wait for the next reading hold nothing back: a token of an issuer nobody knows, an internal one under another
    // name among them, is answered at once, and so it is while a reading lasts.
    [Fact]
    public async Task A_token_never_waits_behind_the_names_that_wait_nor_behind_a_reading()
    {
        var companies = new CountedCompanies();
        using var host = Host(companies);
        var partners = host.Services.GetRequiredService<PartnerProviders>();
        var internalOne = PartnerIssuer.Of("https://sso.acme.example");
        Assert.Null(await partners.FindAsync("entreprise-inexistante", Token));
        companies.Held = new TaskCompletionSource();
        var waiting = partners.FindAsync("entreprise-inexistante", Token);

        var beforeTheReading = partners.LookForAsync(internalOne, Token);
        while (companies.Reads.Count < 2)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(20), Token);
        }

        await Task.Delay(TimeSpan.FromSeconds(1.1), Token);
        var whileItLasts = partners.LookForAsync(internalOne, Token);

        Assert.Equal((true, true, false), (beforeTheReading.IsCompletedSuccessfully, whileItLasts.IsCompletedSuccessfully, waiting.IsCompleted));
        companies.Held.SetResult();
        Assert.Null(await waiting);
    }

    // At most a hundred requests wait for the companies at once, whoever asks: past it, a request is told to come back, a company
    // known here being answered still.
    [Fact]
    public async Task Past_a_hundred_requests_that_wait_for_the_companies_the_next_ones_are_told_to_come_back()
    {
        var companies = new CountedCompanies { Declared = [Company("lumen-bank", lumen.Issuer, seeded: true)] };
        using var host = Host(companies, TimeProvider.System);
        using var browser = Browser(host);
        await StatusAsync(browser, "/bff/partners/entreprise-inexistante/login");
        companies.Held = new TaskCompletionSource();
        var partners = host.Services.GetRequiredService<PartnerProviders>();
        var waiting = Enumerable.Range(0, 100).Select(number => partners.FindAsync("entreprise-" + number, Token)).ToList();

        using var refused = await browser.GetAsync("/bff/partners/entreprise-de-trop/login", Token);
        var known = await StatusAsync(browser, LumenLogin);
        companies.Held.SetResult();

        await AssertUnavailableAsync(refused);
        Assert.Equal(HttpStatusCode.Redirect, known);
        Assert.All(await Task.WhenAll(waiting), Assert.Null);
        Assert.Equal(HttpStatusCode.NotFound, await StatusAsync(browser, "/bff/partners/entreprise-de-trop/login"));
    }

    // A replica that starts under load: the tokens of the instance wait for the first reading, however many, and are all answered.
    [Fact]
    public async Task A_hundred_and_fifty_internal_tokens_on_a_replica_that_starts_are_all_answered()
    {
        var companies = new CountedCompanies { Held = new TaskCompletionSource() };
        using var host = Host(companies);
        using var nadia = Bearer(host, acme.Bearer());

        var asked = Enumerable.Range(0, 150).Select(_ => StatusAsync(nadia, "/api/traffic")).ToList();
        await Task.WhenAny(Task.WhenAny(asked), Task.Delay(TimeSpan.FromSeconds(3), Token));
        companies.Held.SetResult();

        Assert.All(await Task.WhenAll(asked), status => Assert.Equal(HttpStatusCode.OK, status));
    }

    // The people signed in and the tokens of a partner share the one reading of a list a minute old: however many wait for it,
    // each is answered by it, while the names anyone may ask stay a hundred at most.
    [Fact]
    public async Task The_people_and_the_tokens_of_a_partner_that_wait_for_one_reading_are_all_answered_however_many()
    {
        var clock = new FakeTimeProvider(DateTimeOffset.UtcNow);
        var companies = new CountedCompanies { Declared = [Company("lumen-bank", lumen.Issuer, seeded: true)] };
        using var host = Host(companies, clock);
        using var marc = await SignedInAsync(host);
        using var agent = Bearer(host, lumen.Bearer());
        clock.Advance(TimeSpan.FromMinutes(1));
        var reads = companies.Reads.Count;
        companies.Held = new TaskCompletionSource();

        var asked = Enumerable.Range(0, 240).Select(number => StatusAsync(number % 2 == 0 ? marc : agent, "/api/traffic")).ToList();
        await Task.WhenAny(Task.WhenAny(asked), Task.Delay(TimeSpan.FromSeconds(3), Token));
        companies.Held.SetResult();

        Assert.All(await Task.WhenAll(asked), status => Assert.Equal(HttpStatusCode.Forbidden, status));
        Assert.Equal(reads + 1, companies.Reads.Count);
    }

    // Whoever leaves needs no company to be known: the session ends in Foundry, on a replica whose list is a minute old and on one
    // that never read it. The labels of the page name no one and are read all the same, so that it can say what is wrong.
    [Fact]
    public async Task A_partner_signs_out_and_reads_the_labels_while_the_companies_cannot_be_read()
    {
        var clock = new FakeTimeProvider(DateTimeOffset.UtcNow);
        using var first = Host(clock);
        await DeclareAsync(first, "Lumen Bank", lumen.Issuer);
        using var marc = await SignedInAsync(first);
        var logout = await LogoutOfAsync(marc);
        var (_, cookie) = await SignInAsync(first);
        using var kept = WithCookie(first, cookie);
        var logoutElsewhere = await LogoutOfAsync(kept);
        using var second = Host(clock);
        using var elsewhere = WithCookie(second, cookie);
        using var agent = Bearer(first, lumen.Bearer());
        File.Move(Journal, Journal + ".away");
        File.CreateSymbolicLink(Journal, Journal + ".away");
        clock.Advance(TimeSpan.FromMinutes(1));

        var catalogues = (await StatusAsync(marc, Catalogue), await StatusAsync(elsewhere, Catalogue));
        var labels = new[] { await StatusAsync(marc, "/api/messages"), await StatusAsync(elsewhere, "/api/messages"), await StatusAsync(agent, "/api/messages") };
        using var left = await marc.PostAsync(logout, null, Token);
        using var leftElsewhere = await elsewhere.PostAsync(logoutElsewhere, null, Token);
        File.Delete(Journal);
        File.Move(Journal + ".away", Journal);
        clock.Advance(TimeSpan.FromSeconds(1));

        Assert.Equal((HttpStatusCode.ServiceUnavailable, HttpStatusCode.ServiceUnavailable), catalogues);
        Assert.All(labels, status => Assert.Equal(HttpStatusCode.OK, status));
        Assert.Equal((HttpStatusCode.Redirect, HttpStatusCode.Redirect), (left.StatusCode, leftElsewhere.StatusCode));
        Assert.Equal((HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized), (await StatusAsync(marc, Catalogue), await StatusAsync(elsewhere, Catalogue)));
    }

    // The names anyone may ask are bounded from the first reading on, and take no place from the tokens of the instance.
    [Fact]
    public async Task A_hundred_names_on_a_replica_that_starts_keep_the_next_name_out_and_no_internal_token()
    {
        var companies = new CountedCompanies { Held = new TaskCompletionSource() };
        using var host = Host(companies);
        using var nadia = Bearer(host, acme.Bearer());
        var partners = host.Services.GetRequiredService<PartnerProviders>();
        var waiting = Enumerable.Range(0, 100).Select(number => partners.FindAsync("entreprise-" + number, Token)).ToList();

        await Assert.ThrowsAsync<PartnerCompaniesUnavailableException>(() => partners.FindAsync("entreprise-de-trop", Token));
        var token = StatusAsync(nadia, "/api/traffic");
        await Task.WhenAny(token, Task.Delay(TimeSpan.FromSeconds(1), Token));
        companies.Held.SetResult();

        Assert.Equal(HttpStatusCode.OK, await token);
        Assert.All(await Task.WhenAll(waiting), Assert.Null);
    }

    // A reading that gives up by itself (a database that does not answer in time) failed: its caller did not leave.
    [Fact]
    public async Task A_reading_that_times_out_is_a_failure_that_answers_those_who_wait()
    {
        var companies = new CountedCompanies { Held = new TaskCompletionSource() };
        companies.Held.SetCanceled(Token);
        using var host = Host(companies);
        using var agent = Bearer(host, lumen.Bearer());

        Assert.Equal(HttpStatusCode.ServiceUnavailable, await StatusAsync(agent, Catalogue));
    }

    // A reading its caller left halfway answered no one: those who wait behind it have the companies read again.
    [Fact]
    public async Task A_reading_abandoned_by_its_caller_tells_no_one_else_that_a_company_does_not_exist()
    {
        var companies = new CountedCompanies();
        using var host = Host(companies);
        var partners = host.Services.GetRequiredService<PartnerProviders>();
        using var leaving = CancellationTokenSource.CreateLinkedTokenSource(Token);
        Assert.Null(await partners.FindAsync("entreprise-inexistante", Token));
        companies.Declared = [Company("norda-bank", norda.Issuer, seeded: false)];
        companies.Held = new TaskCompletionSource();

        // Both ask within a second of that reading, and wait for the next one, which the first begins then leaves.
        var abandoned = partners.FindAsync("entreprise-inexistante", leaving.Token);
        var waiting = partners.FindAsync("norda-bank", Token);
        while (companies.Reads.Count < 2)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(20), Token);
        }

        await leaving.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => abandoned);
        companies.Held.SetResult();

        Assert.Equal(norda.Issuer, (await waiting)?.Company.Issuer.Value);
    }

    // SSRF: a provider is reached by the public network alone, whoever named it, the settings of the platform included.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_provider_of_a_company_seeded_or_declared_is_reached_by_the_public_network_alone(bool seeded)
    {
        using var host = Host(new CountedCompanies { Declared = [Company("norda-bank", "https://id.nordabank.example", seeded)] });
        var provider = (await host.Services.GetRequiredService<PartnerProviders>().FindAsync("norda-bank", Token))!;

        var plain = await Assert.ThrowsAsync<HttpRequestException>(() => provider.Channel.GetAsync(new Uri(lumen.Issuer + "/jwks"), Token));
        var inside = await Assert.ThrowsAsync<HttpRequestException>(() => provider.Channel.GetAsync(new Uri("https://127.0.0.1/"), Token));

        Assert.Contains("is not reached by https", plain.Message, StringComparison.Ordinal);
        Assert.Contains("is no address of the public network", inside.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_provider_of_a_company_is_reached_where_it_is_on_a_test_network(bool seeded)
    {
        using var host = Host(new CountedCompanies { Declared = [Company("lumen-bank", lumen.Issuer, seeded)] }, TimeProvider.System);
        var provider = (await host.Services.GetRequiredService<PartnerProviders>().FindAsync("lumen-bank", Token))!;

        using var reached = await provider.Channel.GetAsync(new Uri(lumen.Issuer + "/jwks"), Token);

        Assert.Equal(HttpStatusCode.OK, reached.StatusCode);
    }

    [Fact]
    public void A_test_network_setting_that_is_no_boolean_stops_the_start()
    {
        using var host = Host(("foundry:partner-issuers:test-network", "maybe"));

        var refused = Assert.ThrowsAny<Exception>(() => host.CreateClient());

        Assert.Contains("foundry.partner-issuers.test-network: maybe is neither true nor false", refused.ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("true", 1)]
    [InlineData("false", 0)]
    public void An_instance_on_a_test_network_says_so_at_the_start(string testNetwork, int warnings)
    {
        using var host = Host(("foundry:partner-issuers:test-network", testNetwork));
        using var client = host.CreateClient();

        Assert.Equal(warnings, host.Warnings.Count(warning => warning.Contains("foundry.partner-issuers.test-network", StringComparison.Ordinal)));
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <summary>The partner companies cannot be read for now: a problem that says when to ask again, and names no company.</summary>
    private static async Task AssertUnavailableAsync(HttpResponseMessage response)
    {
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(Token);
        Assert.Equal((HttpStatusCode.ServiceUnavailable, "application/problem+json", "PartnerCompaniesUnavailable", 0),
            (response.StatusCode, response.Content.Headers.ContentType!.MediaType, problem.GetProperty("reason").GetString(), problem.GetProperty("parameters").GetArrayLength()));
        Assert.Equal(TimeSpan.FromSeconds(1), response.Headers.RetryAfter!.Delta);
    }

    private string Journal => Path.Combine(folder, "decisions", ".catalogue", "partner-companies.jsonl");

    private SecuredHost Host(params (string Name, string Value)[] settings) => new(acme.Issuer, folder, settings, null);

    private SecuredHost Host(TimeProvider clock) => new(acme.Issuer, folder, [], services => services.Replace(ServiceDescriptor.Singleton(clock)));

    /// <summary>A host whose companies are those of <paramref name="companies"/>, which no scheduled pass reads.</summary>
    private SecuredHost Host(CountedCompanies companies) =>
        new(acme.Issuer, folder, [("foundry:catalogue:partner-projection-interval", "PT0S"), ("foundry:partner-issuers:test-network", "false")],
            services => services.Replace(ServiceDescriptor.Singleton<IPartnerCompaniesGateway>(companies)));

    private SecuredHost Host(CountedCompanies companies, TimeProvider clock) =>
        new(acme.Issuer, folder, [("foundry:catalogue:partner-projection-interval", "PT0S")],
            services => services.Replace(ServiceDescriptor.Singleton<IPartnerCompaniesGateway>(companies)).Replace(ServiceDescriptor.Singleton(clock)));

    /// <summary>A browser that sends this cookie, given by another replica, and keeps none.</summary>
    private static HttpClient WithCookie(SecuredHost host, string cookie)
    {
        var client = host.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false, HandleCookies = false });
        client.DefaultRequestHeaders.Add("Cookie", cookie);
        return client;
    }

    /// <summary>The address that ends the session of this browser.</summary>
    private static async Task<string> LogoutOfAsync(HttpClient browser)
    {
        using var user = await browser.SendAsync(Asked("/bff/user", null), Token);
        return (await user.Content.ReadFromJsonAsync<JsonElement>(Token)).GetProperty("logoutUrl").GetString()!;
    }

    private async Task DeclareAsync(SecuredHost host, string name, string issuer)
    {
        using var administrator = Bearer(host, acme.Bearer());
        using var declared = await administrator.PostAsJsonAsync(Companies, new { name, issuer, administrator = "marc.roy@lumenbank.example" }, Token);
        Assert.Equal(HttpStatusCode.OK, declared.StatusCode);
    }

    /// <summary>Has the host read the declarations again, as the address of a company it does not know does.</summary>
    private static async Task ReadAgainAsync(SecuredHost host)
    {
        using var stranger = Browser(host);
        await StatusAsync(stranger, "/bff/partners/entreprise-inexistante/login");
    }

    private static async Task<HttpClient> SignedInAsync(SecuredHost host)
    {
        var browser = Browser(host);
        using var back = await PartnerIdentityProvider.SignInAsync(browser, LumenLogin);
        Assert.Equal("/#portal/lumen-bank", back.Headers.Location!.OriginalString);
        return browser;
    }

    private static async Task<(HttpStatusCode Status, string Cookie)> SignInAsync(SecuredHost host)
    {
        using var browser = Browser(host);
        using var back = await PartnerIdentityProvider.SignInAsync(browser, LumenLogin);
        return (back.StatusCode, string.Join("; ", back.Headers.GetValues("Set-Cookie").Select(cookie => cookie.Split(';')[0])));
    }

    internal static async Task<HttpStatusCode> StatusAsync(HttpClient client, string path, string? forwardedFor = null)
    {
        using var request = Asked(path, forwardedFor);
        using var response = await client.SendAsync(request, Token);
        return response.StatusCode;
    }

    internal static async Task<string> TextAsync(HttpClient client, string path)
    {
        using var request = Asked(path, null);
        using var response = await client.SendAsync(request, Token);
        return await response.Content.ReadAsStringAsync(Token);
    }

    internal static HttpRequestMessage Asked(string path, string? forwardedFor)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add(BrowserSession.CsrfHeader, "1");
        if (forwardedFor is not null)
        {
            request.Headers.Add("X-Forwarded-For", forwardedFor);
        }

        return request;
    }

    internal static HttpClient Browser(SecuredHost host) =>
        host.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false, HandleCookies = true });

    internal static HttpClient Bearer(SecuredHost host, string token)
    {
        var client = host.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    /// <summary>The host with the browser session on, on a test network, its state and its keys in the folder of the test.</summary>
    internal sealed class SecuredHost(string issuer, string folder, (string Name, string Value)[] settings, Action<IServiceCollection>? services) : WebApplicationFactory<Program>
    {
        private readonly WarningsKept warnings = new();

        public IReadOnlyList<string> Warnings => warnings.Kept;

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.WitnessTheContract();
            builder.UseSetting("foundry:otlp:http:port", "0");
            builder.UseSetting("foundry:otlp:grpc:port", "0");
            builder.UseSetting("foundry:traffic:tokens-path", Path.Combine(AppContext.BaseDirectory, "Simulations", "traffic", "tokens.properties"));
            builder.UseSetting("foundry:team-spaces:directory", Path.Combine(AppContext.BaseDirectory, "Simulations", "team-spaces"));
            builder.UseSetting("foundry:decisions:directory", Path.Combine(folder, "decisions"));
            builder.UseSetting("foundry:partner-issuers:test-network", "true");
            builder.UseSetting("FOUNDRY_OIDC_AUTH_SERVER_URL", issuer);
            // Its people act themselves with their token here, as from the page of Microcks: another token would administer nothing.
            builder.UseSetting("FOUNDRY_OIDC_PERSON_CLIENTS", "microcks-foundry");
            builder.UseSetting("FOUNDRY_BFF_CLIENT_ID", "foundry-bff");
            builder.UseSetting("FOUNDRY_BFF_CLIENT_KEY_FILE", Path.Combine(folder, "client.pem"));
            builder.UseSetting("FOUNDRY_BFF_COOKIE_KEY_FILE", Path.Combine(folder, "cookie.key"));
            foreach (var (name, value) in settings)
            {
                builder.UseSetting(name, value);
            }

            builder.ConfigureLogging(logging => logging.AddProvider(warnings));
            if (services is not null)
            {
                builder.ConfigureTestServices(services);
            }
        }
    }

    private static PartnerDeclaration Company(string slug, string issuer, bool seeded) => new(
        new FederatedCompany(new PartnerCompany(new PartnerCompanyId(slug), slug), new PartnerFederation(PartnerIssuer.Of(issuer), null)),
        seeded ? null : new PartnerDecisionTrace(new PartnerDecider("Nadia"), DateTimeOffset.UnixEpoch));

    /// <summary>The companies a test declares, and when each reading began.</summary>
    private sealed class CountedCompanies : IPartnerCompaniesGateway
    {
        public IReadOnlyList<PartnerDeclaration> Declared { get; set; } = [];

        public List<TimeSpan> Reads { get; } = [];

        /// <summary>What every reading waits for, when set.</summary>
        public TaskCompletionSource? Held { get; set; }

        public async Task<PartnerCompanies> ReadAsync(CancellationToken cancellationToken)
        {
            Reads.Add(Stopwatch.GetElapsedTime(0));
            await (Held?.Task.WaitAsync(cancellationToken) ?? Task.CompletedTask);
            return PartnerCompanies.Of(Declared);
        }
    }

    /// <summary>The warnings a host logged.</summary>
    internal sealed class WarningsKept : ILoggerProvider, ILogger
    {
        private readonly List<string> kept = [];

        public IReadOnlyList<string> Kept
        {
            get
            {
                lock (kept)
                {
                    return [.. kept];
                }
            }
        }

        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel == LogLevel.Warning;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (logLevel == LogLevel.Warning)
            {
                lock (kept)
                {
                    kept.Add(formatter(state, exception));
                }
            }
        }

        public void Dispose()
        {
        }
    }
}
