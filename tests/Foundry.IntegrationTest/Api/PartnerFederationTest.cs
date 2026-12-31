using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Foundry.Api.Security;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.IntegrationTest.Containers;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// A partner company welcomed by its federated identity (FR-603, NFR-07, #604), with three realms of the shared Keycloak:
/// <c>foundry</c>, the internal issuer (<c>administrator</c>, who declares), <c>lumen-bank</c> (Marc, the administrator declared
/// for Lumen Bank, whose account also carries the groups <c>payments-team</c> and <c>foundry-admins</c>, so that a partner naming
/// internal groups gains nothing) and <c>norda-bank</c> (Ana). No company is seeded: each is declared through the API and signs
/// its people in without a restart, by the browser session, client <c>foundry-bff</c> authenticated by <c>private_key_jwt</c>.
/// The access tokens live twenty seconds, held for a minute: a session is renewed at its provider once that minute is over.
/// </summary>
public sealed class PartnerFederationTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private const string Companies = "/api/admin/partner-companies";
    private const string Portals = "/api/partner/portals/";

    private static readonly RSA Key = RSA.Create(2048);
    private static readonly string CookieKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

    // AC-01, AC-02: the administrator declares Lumen Bank; Marc signs in at his issuer, without a restart, and arrives
    // administrator on his portal; he stays there when his session is renewed, and leaves it at his own provider.
    [Fact]
    public async Task Marc_signs_in_at_the_issuer_declared_for_Lumen_Bank_and_arrives_administrator_on_its_portal_without_a_restart()
    {
        var clock = new FakeTimeProvider(DateTimeOffset.UtcNow);
        using var host = await HostAsync(clock: clock);
        using var administrator = await BearerOf(host, "foundry", "administrator");
        using var marc = Browser(host);
        using var before = await marc.GetAsync(Portals + "lumen-bank", Token);

        using var declared = await DeclareAsync(administrator, "Lumen Bank", Realm("lumen-bank"), "Marc.Roy@LumenBank.example");
        var address = await ReadAsync(marc, Portals + "lumen-bank");
        var (back, _) = await SignInAsync(marc, "lumen-bank", "marc");
        var portal = await ReadAsync(marc, Portals + "lumen-bank");
        clock.Advance(TimeSpan.FromMinutes(1));
        var catalogue = await ReadAsync(marc, "/api/partner/catalogue");

        Assert.Equal(HttpStatusCode.NotFound, before.StatusCode);
        Assert.Equal(HttpStatusCode.OK, declared.StatusCode);
        var listed = Assert.Single((await declared.Content.ReadFromJsonAsync<JsonElement>(Token)).GetProperty("companies").EnumerateArray());
        Assert.Equal(("lumen-bank", "Lumen Bank", Realm("lumen-bank"), "Marc.Roy@LumenBank.example", "administrator"),
            (Text(listed, "company"), Text(listed, "name"), Text(listed, "issuer"), Text(listed, "administrator"), Text(listed, "declaredBy")));
        Assert.Equal(DateTime.UtcNow, listed.GetProperty("declaredAt").GetDateTimeOffset().UtcDateTime, TimeSpan.FromMinutes(1));
        Assert.Equal("""{"company":"lumen-bank","name":"Lumen Bank","address":"lumen-bank","signIn":"/bff/partners/lumen-bank/login"}""", address);
        Assert.Equal("/#portal/lumen-bank", back);
        Assert.Equal("""{"company":"lumen-bank","name":"Lumen Bank","address":"lumen-bank","signIn":null}""", portal);
        Assert.Equal("""{"company":"lumen-bank","name":"Lumen Bank","apis":[],"administrator":true,"notices":[]}""", catalogue);

        using var person = await marc.SendAsync(WithCsrf(HttpMethod.Get, "/bff/user"), Token);
        var logout = (await person.Content.ReadFromJsonAsync<JsonElement>(Token)).GetProperty("logoutUrl").GetString()!;
        using var signedOut = await marc.PostAsync(logout, null, Token);
        using var after = await marc.SendAsync(WithCsrf(HttpMethod.Get, "/api/partner/catalogue"), Token);
        Assert.StartsWith(Realm("lumen-bank") + "/protocol/openid-connect/logout?", signedOut.Headers.Location!.ToString(), StringComparison.Ordinal);
        Assert.Contains(Uri.EscapeDataString("https://localhost/bff/partners/lumen-bank/signed-out"), signedOut.Headers.Location!.Query, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.Unauthorized, after.StatusCode);
    }

    // AC-03, NFR-07: the portal of another company answers Ana as that of a company that does not exist, byte for byte.
    [Fact]
    public async Task Ana_of_Norda_Bank_reads_at_the_portal_of_Lumen_Bank_the_answer_of_a_company_that_does_not_exist()
    {
        using var host = await HostAsync();
        using var administrator = await BearerOf(host, "foundry", "administrator");
        (await DeclareAsync(administrator, "Lumen Bank", Realm("lumen-bank"), "marc.roy@lumenbank.example")).Dispose();
        (await DeclareAsync(administrator, "Norda Bank", Realm("norda-bank"), "ana.silva@nordabank.example")).Dispose();
        using var ana = Browser(host);
        await SignInAsync(ana, "norda-bank", "ana");

        using var nowhere = await ana.SendAsync(WithCsrf(HttpMethod.Get, Portals + "entreprise-inexistante"), Token);
        using var lumen = await ana.SendAsync(WithCsrf(HttpMethod.Get, Portals + "lumen-bank"), Token);
        using var signInNowhere = await ana.GetAsync("/bff/partners/entreprise-inexistante/login", Token);

        Assert.Equal((HttpStatusCode.NotFound, HttpStatusCode.NotFound, HttpStatusCode.NotFound), (nowhere.StatusCode, lumen.StatusCode, signInNowhere.StatusCode));
        var body = await lumen.Content.ReadAsByteArrayAsync(Token);
        Assert.Equal(await nowhere.Content.ReadAsByteArrayAsync(Token), body);
        Assert.Equal(HeadersOf(nowhere), HeadersOf(lumen));
        Assert.Equal("Page introuvable", JsonDocument.Parse(body).RootElement.GetProperty("detail").GetString());
        Assert.DoesNotContain("Lumen", System.Text.Encoding.UTF8.GetString(body), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"name\":\"Norda Bank\"", await ReadAsync(ana, Portals + "norda-bank"), StringComparison.Ordinal);
    }

    // #607, FR-609, FR-607, NFR-07: Léa reads the notice of the breaking change of an API open to her company and its page, their
    // answers holding nothing of the team, of its consumers nor of what is masked; Ana, to whose company it is not open, reads
    // nothing of it, and its page answers her as that of an API that does not exist, byte for byte.
    [Fact]
    public async Task Lea_reads_the_breaking_change_of_the_API_open_to_Lumen_Bank_and_Ana_of_Norda_Bank_learns_nothing_of_it()
    {
        var decisions = Directory.CreateTempSubdirectory("foundry-partner-changes-").FullName;
        await PartnerChangesSeed.WriteAsync(decisions, Token);
        using var host = await HostAsync(decisions);
        using var administrator = await BearerOf(host, "foundry", "administrator");
        (await DeclareAsync(administrator, "Lumen Bank", Realm("lumen-bank"), "marc.roy@lumenbank.example")).Dispose();
        (await DeclareAsync(administrator, "Norda Bank", Realm("norda-bank"), "ana.silva@nordabank.example")).Dispose();
        await CatalogueModule.PartnerProjectionPassOf(host.Services)(PassId.New(), Token);
        using var lea = Browser(host);
        using var ana = Browser(host);
        await SignInAsync(lea, "lumen-bank", "lea");
        await SignInAsync(ana, "norda-bank", "ana");

        var home = await ReadAsync(lea, "/api/partner/catalogue");
        var changes = await ReadAsync(lea, "/api/partner/apis/acme-payments/changes");
        var elsewhere = await ReadAsync(ana, "/api/partner/catalogue");
        using var closed = await ana.SendAsync(WithCsrf(HttpMethod.Get, "/api/partner/apis/acme-payments/changes"), Token);
        using var nowhere = await ana.SendAsync(WithCsrf(HttpMethod.Get, "/api/partner/apis/acme-nowhere/changes"), Token);
        using var internalPerson = await administrator.GetAsync("/api/partner/apis/acme-payments/changes", Token);

        Assert.EndsWith("\"notices\":[{\"api\":\"acme-payments\",\"operation\":\"refunds.create\",\"publishedOn\":\"2026-12-15\"}]}", home, StringComparison.Ordinal);
        var version = Assert.Single(JsonDocument.Parse(changes).RootElement.GetProperty("versions").EnumerateArray());
        Assert.Equal(("2.3.0", "3.0.0", "2027-03-31"), (Text(version, "currentVersion"), Text(version, "proposedVersion"), Text(version, "servedUntil")));
        Assert.True(version.GetProperty("proposed").GetBoolean());
        var change = Assert.Single(version.GetProperty("changes").EnumerateArray());
        var guide = change.GetProperty("guide");
        Assert.Equal(("refunds.create", "required", "2026-12-15"), (Text(change, "operation"), Text(change.GetProperty("change"), "kind"), Text(guide, "reviewedOn")));
        Assert.DoesNotContain("Reason", Text(guide, "before"), StringComparison.Ordinal);
        Assert.Contains("Reason = RefundReason.CustomerRequest", Text(guide, "after"), StringComparison.Ordinal);
        Assert.All(PartnerChangesSeed.Internal, hidden => Assert.DoesNotContain(hidden, System.Text.RegularExpressions.Regex.Unescape(home + changes), StringComparison.OrdinalIgnoreCase));
        Assert.Equal("""{"company":"norda-bank","name":"Norda Bank","apis":[],"administrator":true,"notices":[]}""", elsewhere);
        Assert.Equal((HttpStatusCode.NotFound, HttpStatusCode.NotFound, HttpStatusCode.Forbidden), (closed.StatusCode, nowhere.StatusCode, internalPerson.StatusCode));
        Assert.Equal(await nowhere.Content.ReadAsByteArrayAsync(Token), await closed.Content.ReadAsByteArrayAsync(Token));
        Assert.Equal(HeadersOf(nowhere), HeadersOf(closed));
        // Lucas, of its owner team, alone is told that one of the two published changes is not read by the partners.
        using var lucas = await BearerOf(host, "foundry", "lucas");
        var tab = await lucas.GetFromJsonAsync<JsonElement>("/api/portal/apis/acme-payments/partners", Token);
        Assert.Equal((true, 1), (tab.GetProperty("changeable").GetBoolean(), tab.GetProperty("guidesWithheld").GetInt32()));
        Directory.Delete(decisions, recursive: true);
    }

    // AC-04, Q2: the internal issuer never federates a partner, however it is written; nothing is kept.
    [Theory]
    [InlineData("")]
    [InlineData("/")]
    public async Task The_internal_issuer_is_refused_for_a_partner_company_and_nothing_is_listed(string end)
    {
        using var host = await HostAsync();
        using var administrator = await BearerOf(host, "foundry", "administrator");
        administrator.DefaultRequestHeaders.AcceptLanguage.ParseAdd("fr");

        using var refused = await DeclareAsync(administrator, "Lumen Bank", Realm("foundry") + end, "marc.roy@lumenbank.example");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, refused.StatusCode);
        var problem = await refused.Content.ReadFromJsonAsync<JsonElement>(Token);
        Assert.Equal(("PartnerIssuerReserved", "cet émetteur est réservé à l'interne"), (Text(problem, "reason"), Text(problem, "detail")));
        Assert.Equal("""{"companies":[],"decisions":[]}""", await administrator.GetStringAsync(new Uri(Companies, UriKind.Relative), Token));
    }

    // Q1, principle 7: neither a partner, whatever its groups, nor an internal person declares or lists the companies.
    [Fact]
    public async Task Neither_Marc_whose_groups_name_the_administrators_nor_an_internal_person_reaches_the_declarations()
    {
        using var host = await HostAsync();
        using var administrator = await BearerOf(host, "foundry", "administrator");
        (await DeclareAsync(administrator, "Lumen Bank", Realm("lumen-bank"), "marc.roy@lumenbank.example")).Dispose();
        using var marc = Browser(host);
        await SignInAsync(marc, "lumen-bank", "marc");
        using var nadia = await BearerOf(host, "foundry", "nadia");

        using var listed = await marc.SendAsync(WithCsrf(HttpMethod.Get, Companies), Token);
        using var traffic = await marc.SendAsync(WithCsrf(HttpMethod.Get, "/api/traffic"), Token);
        using var refused = await DeclareAsync(nadia, "Norda Bank", Realm("norda-bank"), "ana.silva@nordabank.example");
        using var internalPerson = await nadia.GetAsync(Portals + "lumen-bank", Token);

        Assert.Equal((HttpStatusCode.Forbidden, HttpStatusCode.Forbidden), (listed.StatusCode, traffic.StatusCode));
        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        Assert.Equal("NotAnAdministrator", Text(await refused.Content.ReadFromJsonAsync<JsonElement>(Token), "reason"));
        Assert.Equal(HttpStatusCode.NotFound, internalPerson.StatusCode);
    }

    // Q5: the company one replica declares signs its people in on the other one, and its bearer tokens are read there; before,
    // a token of its issuer is no token.
    [Fact]
    public async Task A_company_one_replica_declares_is_known_of_the_other_one_without_a_restart()
    {
        var shared = Directory.CreateTempSubdirectory("foundry-partner-federation-shared-").FullName;
        using var first = await HostAsync(shared);
        using var second = await HostAsync(shared);
        using var administrator = await BearerOf(first, "foundry", "administrator");
        using var agent = await BearerOf(second, "lumen-bank", "marc");
        using var before = await agent.GetAsync("/api/partner/catalogue", Token);

        (await DeclareAsync(administrator, "Lumen Bank", Realm("lumen-bank"), "marc.roy@lumenbank.example")).Dispose();
        using var marc = Browser(second);
        var (back, _) = await SignInAsync(marc, "lumen-bank", "marc");
        using var after = await agent.GetAsync("/api/partner/catalogue", Token);
        using var insider = await agent.GetAsync("/api/traffic", Token);

        Assert.Equal(HttpStatusCode.Unauthorized, before.StatusCode);
        Assert.Equal("/#portal/lumen-bank", back);
        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.Forbidden), (after.StatusCode, insider.StatusCode));
    }

    // Principle 7: a session outlives neither its company nor its issuer: once the platform no longer seeds the company, the
    // session of its person is over, never read as an internal one.
    [Fact]
    public async Task A_session_of_a_company_the_platform_no_longer_knows_is_over()
    {
        var shared = Directory.CreateTempSubdirectory("foundry-partner-federation-gone-").FullName;
        using var seeding = await HostAsync(shared, seeded: Realm("lumen-bank"));
        using var marc = Browser(seeding);
        var (_, cookie) = await SignInAsync(marc, "lumen-bank", "marc");
        using var without = await HostAsync(shared);
        using var browser = Browser(without);
        using var request = WithCsrf(HttpMethod.Get, "/api/traffic");
        request.Headers.Add("Cookie", cookie);

        using var refused = await browser.SendAsync(request, Token);

        Assert.Equal(HttpStatusCode.Unauthorized, refused.StatusCode);
    }

    // #867, with two real providers and two replicas: the administrator changes the address, which leaves Marc where he is, then
    // the issuer, which is over for the former realm on the other replica within a minute, then withdraws the company: neither
    // realm opens anything any more.
    [Fact]
    public async Task A_company_that_moves_to_another_realm_then_is_withdrawn_takes_the_sessions_and_the_tokens_of_each_with_it()
    {
        var shared = Directory.CreateTempSubdirectory("foundry-partner-federation-moved-").FullName;
        // Behind the clock of Keycloak whatever it advances by: a token issued before the issuer federates the company is refused.
        var clock = new FakeTimeProvider(DateTimeOffset.UtcNow.AddMinutes(-5));
        using var first = await HostAsync(shared, clock: clock);
        using var second = await HostAsync(shared, clock: clock);
        using var administrator = await BearerOf(first, "foundry", "administrator");
        (await DeclareAsync(administrator, "Lumen Bank", Realm("lumen-bank"), "marc.roy@lumenbank.example")).Dispose();
        using var marc = Browser(second);
        await SignInAsync(marc, "lumen-bank", "marc");
        using var agentOfMarc = await BearerOf(second, "lumen-bank", "marc");

        await ChangeAsync(administrator, "Lumen Bank", "lumen-group", Realm("lumen-bank"), "marc.roy@lumenbank.example");
        clock.Advance(TimeSpan.FromMinutes(1));
        var moved = (await ReadAsync(marc, Portals + "lumen-bank"), await StatusAsync(agentOfMarc, "/api/partner/catalogue"));
        using var marcAgain = Browser(second);
        var (back, _) = await SignInAsync(marcAgain, "lumen-bank", "marc");

        await ChangeAsync(administrator, "Lumen Bank", "lumen-group", Realm("norda-bank"), "ana.silva@nordabank.example");
        clock.Advance(TimeSpan.FromMinutes(1));
        var former = (await StatusAsync(marc, "/api/partner/catalogue"), await StatusAsync(agentOfMarc, "/api/partner/catalogue"));
        using var ana = Browser(second);
        await SignInAsync(ana, "lumen-bank", "ana");
        using var agentOfAna = await BearerOf(second, "norda-bank", "ana");
        var latter = (await StatusAsync(ana, Portals + "lumen-group"), await StatusAsync(agentOfAna, "/api/partner/catalogue"));

        using var withdrawn = await administrator.DeleteAsync(Companies + "/lumen-bank?revision=" + await RevisionAsync(administrator), Token);
        clock.Advance(TimeSpan.FromMinutes(1));

        Assert.Equal(("""{"company":"lumen-bank","name":"Lumen Bank","address":"lumen-group","signIn":null}""", HttpStatusCode.OK), moved);
        Assert.Equal("/#portal/lumen-bank", back);
        Assert.Equal((HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized), former);
        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), latter);
        Assert.Equal(HttpStatusCode.OK, withdrawn.StatusCode);
        Assert.Equal((HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized), (await StatusAsync(ana, "/api/partner/catalogue"), await StatusAsync(agentOfAna, "/api/partner/catalogue")));
        Assert.Equal((HttpStatusCode.NotFound, HttpStatusCode.NotFound), (await StatusAsync(ana, Portals + "lumen-group"), await StatusAsync(ana, Portals + "lumen-bank")));
    }

    // Security: the provider of a partner speaks for its own issuer alone. One that announces the internal issuer signs no one in.
    [Fact]
    public async Task A_provider_that_announces_another_issuer_than_the_one_declared_signs_no_one_in()
    {
        await using var impostor = await ImpostorAsync();
        using var host = await HostAsync();
        using var administrator = await BearerOf(host, "foundry", "administrator");
        (await DeclareAsync(administrator, "Lumen Bank", impostor.Urls.First(), "marc.roy@lumenbank.example")).Dispose();
        using var marc = Browser(host);

        using var login = await marc.GetAsync("/bff/partners/lumen-bank/login", Token);

        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        Assert.Equal("/?login_error=access_denied#portal/lumen-bank", login.Headers.Location!.OriginalString);
    }

    // Security: outside a test network, an issuer is only declared by its https address, which Foundry never looks up then.
    [Fact]
    public async Task An_issuer_without_https_is_refused_on_an_instance_that_is_no_test_one()
    {
        using var host = await HostAsync(testNetwork: false);
        using var administrator = await BearerOf(host, "foundry", "administrator");

        using var refused = await DeclareAsync(administrator, "Lumen Bank", Realm("lumen-bank"), "marc.roy@lumenbank.example");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, refused.StatusCode);
        Assert.Equal("PartnerIssuerUnreadable", Text(await refused.Content.ReadFromJsonAsync<JsonElement>(Token), "reason"));
    }

    [Fact]
    public async Task The_sign_in_of_a_partner_comes_back_only_to_a_page_of_foundry()
    {
        using var host = await HostAsync(seeded: Realm("lumen-bank"));
        using var browser = Browser(host);

        using var login = await browser.GetAsync("/bff/partners/lumen-bank/login?returnUrl=" + Uri.EscapeDataString("https://elsewhere.example/"), Token);

        Assert.Equal(HttpStatusCode.BadRequest, login.StatusCode);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private string Realm(string realm) => KeycloakSignIn.RealmOf(infrastructure, realm);

    private static string? Text(JsonElement of, string property) => of.GetProperty(property).GetString();

    /// <summary>The headers of an answer, but its date and the cookie of the session, encrypted anew each time it is renewed.</summary>
    private static string HeadersOf(HttpResponseMessage response) => string.Join('\n', response.Headers.Concat(response.Content.Headers)
        .Where(header => header.Key is not ("Date" or "Set-Cookie")).Select(header => header.Key + ": " + string.Join(',', header.Value)));

    private static Task<HttpResponseMessage> DeclareAsync(HttpClient caller, string name, string issuer, string administrator) =>
        caller.PostAsJsonAsync(Companies, new { name, issuer, administrator }, Token);

    private static async Task ChangeAsync(HttpClient caller, string name, string address, string issuer, string administrator)
    {
        var form = new { name, address, issuer, administrator, revision = await RevisionAsync(caller) };
        using var changed = await caller.PutAsJsonAsync(Companies + "/lumen-bank", form, Token);
        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
    }

    private static async Task<string?> RevisionAsync(HttpClient caller) =>
        Text(Assert.Single((await caller.GetFromJsonAsync<JsonElement>(Companies, Token)).GetProperty("companies").EnumerateArray()), "revision");

    private static async Task<HttpStatusCode> StatusAsync(HttpClient caller, string path)
    {
        using var response = await caller.SendAsync(WithCsrf(HttpMethod.Get, path), Token);
        return response.StatusCode;
    }

    private static Task<(string Back, string Cookie)> SignInAsync(HttpClient browser, string company, string user) =>
        KeycloakSignIn.AsAsync(browser, $"/bff/partners/{company}/login", user, $"/bff/partners/{company}/callback");

    private static async Task<string> ReadAsync(HttpClient browser, string path)
    {
        using var response = await browser.SendAsync(WithCsrf(HttpMethod.Get, path), Token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadAsStringAsync(Token);
    }

    private static HttpRequestMessage WithCsrf(HttpMethod method, string path)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Add(BrowserSession.CsrfHeader, "1");
        request.Headers.AcceptLanguage.ParseAdd("fr");
        return request;
    }

    private static HttpClient Browser(PartnerFederationHost host) =>
        host.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false, HandleCookies = true });

    private async Task<HttpClient> BearerOf(PartnerFederationHost host, string realm, string user)
    {
        var client = host.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await KeycloakSignIn.BearerAsync(infrastructure, realm, user));
        return client;
    }

    /// <summary>A provider whose discovery document is the one of the internal issuer.</summary>
    private async Task<WebApplication> ImpostorAsync()
    {
        using var client = new HttpClient();
        var announced = await client.GetStringAsync(new Uri(Realm("foundry") + "/.well-known/openid-configuration"), Token);
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        var impostor = builder.Build();
        impostor.MapGet("/.well-known/openid-configuration", () => Results.Text(announced, "application/json"));
        await impostor.StartAsync(Token);
        return impostor;
    }

    private async Task<PartnerFederationHost> HostAsync(string? decisions = null, string? seeded = null, bool testNetwork = true, TimeProvider? clock = null)
    {
        await KeycloakSignIn.RegisterAsync(infrastructure, "lumen-bank", Key);
        await KeycloakSignIn.RegisterAsync(infrastructure, "norda-bank", Key);
        var folder = Directory.CreateTempSubdirectory("foundry-partner-federation-").FullName;
        var file = Path.Combine(folder, "client.pem");
        await File.WriteAllTextAsync(file, Key.ExportPkcs8PrivateKeyPem(), Token);
        var cookieKey = Path.Combine(folder, "cookie.key");
        await File.WriteAllTextAsync(cookieKey, CookieKey, Token);
        return new PartnerFederationHost(Realm("foundry"), file, cookieKey, decisions ?? Path.Combine(folder, "decisions"), seeded, testNetwork, clock);
    }

    /// <summary>The host with the browser session on, on a test network; Lumen Bank seeded by its settings when an issuer is given.</summary>
    private sealed class PartnerFederationHost(string realm, string keyFile, string cookieKeyFile, string decisions, string? seeded, bool testNetwork, TimeProvider? clock)
        : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.WitnessTheContract();
            builder.UseSetting("foundry:otlp:http:port", "0");
            builder.UseSetting("foundry:otlp:grpc:port", "0");
            builder.UseSetting("foundry:traffic:tokens-path", Path.Combine(AppContext.BaseDirectory, "Simulations", "traffic", "tokens.properties"));
            builder.UseSetting("foundry:team-spaces:directory", Path.Combine(AppContext.BaseDirectory, "Simulations", "team-spaces"));
            builder.UseSetting("foundry:decisions:directory", decisions);
            builder.UseSetting("foundry:partner-issuers:test-network", testNetwork ? "true" : "false");
            builder.UseSetting("FOUNDRY_OIDC_AUTH_SERVER_URL", realm);
            // Its people act themselves with their token here, as from the page of Microcks: another token would administer nothing.
            builder.UseSetting("FOUNDRY_OIDC_PERSON_CLIENTS", "microcks-foundry");
            builder.UseSetting("FOUNDRY_BFF_CLIENT_ID", KeycloakSignIn.Client);
            builder.UseSetting("FOUNDRY_BFF_CLIENT_KEY_FILE", keyFile);
            builder.UseSetting("FOUNDRY_BFF_COOKIE_KEY_FILE", cookieKeyFile);
            if (clock is not null)
            {
                builder.ConfigureTestServices(services => services.Replace(ServiceDescriptor.Singleton(clock)));
            }

            if (seeded is not null)
            {
                builder.UseSetting("foundry:partners", "lumen-bank");
                builder.UseSetting("foundry:partner:lumen-bank:name", "Lumen Bank");
                builder.UseSetting("foundry:partner:lumen-bank:issuer", seeded);
            }
        }
    }
}
