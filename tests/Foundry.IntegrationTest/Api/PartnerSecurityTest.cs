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
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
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
        acme = await PartnerIdentityProvider.StartAsync(new() { ["sub"] = "nadia", ["preferred_username"] = "Nadia", ["groups"] = InternalGroups, ["foundry_partner"] = "partner:lumen-bank" });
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
        ["groups"] = InternalGroups,
        ["foundry_partner"] = "partner:norda-bank",
    };

    // Principle 7: on the very host Marc signed in at, once his company is no longer in the list, his session is over and his
    // token is no token: neither is ever read as an internal administrator's.
    [Theory]
    [InlineData("/api/traffic")]
    [InlineData(Companies)]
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

    // A replica that cannot read the declarations does not know whether the company exists: it fails, and ends no session.
    [Fact]
    public async Task A_replica_whose_storage_fails_for_a_while_ends_no_session()
    {
        using var first = Host();
        await DeclareAsync(first, "Lumen Bank", lumen.Issuer);
        var (_, cookie) = await SignInAsync(first);
        File.Move(Journal, Journal + ".away");
        File.CreateSymbolicLink(Journal, Journal + ".away");
        using var second = Host();
        using var marc = second.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false, HandleCookies = false });
        marc.DefaultRequestHeaders.Add("Cookie", cookie);

        var meanwhile = await StatusAsync(marc, Catalogue);
        File.Delete(Journal);
        File.Move(Journal + ".away", Journal);

        Assert.Equal((HttpStatusCode.InternalServerError, HttpStatusCode.OK), (meanwhile, await StatusAsync(marc, Catalogue)));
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
        await using var brief = await PartnerIdentityProvider.StartAsync(Marc, expiresIn: 1);
        using var host = Host();
        await DeclareAsync(host, "Lumen Bank", brief.Issuer);
        using var marc = await SignedInAsync(host);

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.Forbidden), (await StatusAsync(marc, Catalogue), await StatusAsync(marc, "/api/traffic")));
        Assert.Equal(3, brief.Exchanges);
    }

    [Theory]
    [InlineData("a.b.c")]
    [InlineData("..")]
    [InlineData("e30.e30.e30")]
    [InlineData("W10.W10.W10")]
    [InlineData("eyJhbGciOiJSUzI1NiJ9.eyJpc3MiOjV9.eA")]
    [InlineData("eyJhbGciOiJSUzI1NiJ9.eyJpc3MiOlsieCJdfQ.eA")]
    [InlineData("eyJhbGciOiJSUzI1NiJ9.eyJpc3MiOiJodHRwOi8vYS4uYi8ifQ.eA")]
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

    [Fact]
    public async Task A_provider_that_does_not_say_how_long_its_token_lives_is_asked_again_five_minutes_later()
    {
        await using var silent = await PartnerIdentityProvider.StartAsync(Marc, expiresIn: null);
        var clock = new FakeTimeProvider(DateTimeOffset.UtcNow);
        using var host = Host(clock);
        await DeclareAsync(host, "Lumen Bank", silent.Issuer);
        using var marc = await SignedInAsync(host);

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), (await StatusAsync(marc, Catalogue), await StatusAsync(marc, Catalogue)));
        Assert.Equal(2, silent.Exchanges);
        clock.Advance(TimeSpan.FromMinutes(5));
        Assert.Equal(HttpStatusCode.OK, await StatusAsync(marc, Catalogue));
        Assert.Equal(3, silent.Exchanges);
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

    // Behind a proxy the platform declares (the setting of ASP.NET Core), the client is the one the proxy names.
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
        Assert.Equal(HttpStatusCode.NotFound, await StatusAsync(browser, "/api/partner/portals/lumen-bank", "203.0.113.8"));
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

    // SSRF: the provider an administrator typed is reached by the public network alone; the one the settings seed, where it is.
    [Fact]
    public async Task The_provider_declared_is_reached_by_the_public_network_alone_and_the_one_seeded_where_it_is()
    {
        using var host = Host(new CountedCompanies { Declared = [Company("lumen-bank", lumen.Issuer, seeded: true), Company("norda-bank", "https://id.nordabank.example", seeded: false)] });
        var partners = host.Services.GetRequiredService<PartnerProviders>();
        var seeded = (await partners.FindAsync("lumen-bank", Token))!;
        var declared = (await partners.FindAsync("norda-bank", Token))!;

        using var reached = await seeded.Channel.GetAsync(new Uri(lumen.Issuer + "/jwks"), Token);
        var plain = await Assert.ThrowsAsync<HttpRequestException>(() => declared.Channel.GetAsync(new Uri(lumen.Issuer + "/jwks"), Token));
        var inside = await Assert.ThrowsAsync<HttpRequestException>(() => declared.Channel.GetAsync(new Uri("https://127.0.0.1/"), Token));

        Assert.Equal(HttpStatusCode.OK, reached.StatusCode);
        Assert.Contains("is not reached by https", plain.Message, StringComparison.Ordinal);
        Assert.Contains("is no address of the public network", inside.Message, StringComparison.Ordinal);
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

    private string Journal => Path.Combine(folder, "decisions", ".catalogue", "partner-companies.jsonl");

    private SecuredHost Host(params (string Name, string Value)[] settings) => new(acme.Issuer, folder, settings, null);

    private SecuredHost Host(TimeProvider clock) => new(acme.Issuer, folder, [], services => services.Replace(ServiceDescriptor.Singleton(clock)));

    /// <summary>A host whose companies are those of <paramref name="companies"/>, which no scheduled pass reads.</summary>
    private SecuredHost Host(CountedCompanies companies) =>
        new(acme.Issuer, folder, [("foundry:catalogue:partner-projection-interval", "PT0S"), ("foundry:partner-issuers:test-network", "false")],
            services => services.Replace(ServiceDescriptor.Singleton<IPartnerCompaniesGateway>(companies)));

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

    private static async Task<HttpStatusCode> StatusAsync(HttpClient client, string path, string? forwardedFor = null)
    {
        using var request = Asked(path, forwardedFor);
        using var response = await client.SendAsync(request, Token);
        return response.StatusCode;
    }

    private static async Task<string> TextAsync(HttpClient client, string path)
    {
        using var request = Asked(path, null);
        using var response = await client.SendAsync(request, Token);
        return await response.Content.ReadAsStringAsync(Token);
    }

    private static HttpRequestMessage Asked(string path, string? forwardedFor)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add(BrowserSession.CsrfHeader, "1");
        if (forwardedFor is not null)
        {
            request.Headers.Add("X-Forwarded-For", forwardedFor);
        }

        return request;
    }

    private static HttpClient Browser(SecuredHost host) =>
        host.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false, HandleCookies = true });

    private static HttpClient Bearer(SecuredHost host, string token)
    {
        var client = host.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    /// <summary>The host with the browser session on, on a test network, its state and its keys in the folder of the test.</summary>
    private sealed class SecuredHost(string issuer, string folder, (string Name, string Value)[] settings, Action<IServiceCollection>? services) : WebApplicationFactory<Program>
    {
        private readonly WarningsKept warnings = new();

        public IReadOnlyList<string> Warnings => warnings.Kept;

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseSetting("foundry:otlp:http:port", "0");
            builder.UseSetting("foundry:otlp:grpc:port", "0");
            builder.UseSetting("foundry:traffic:tokens-path", Path.Combine(AppContext.BaseDirectory, "Simulations", "traffic", "tokens.properties"));
            builder.UseSetting("foundry:team-spaces:directory", Path.Combine(AppContext.BaseDirectory, "Simulations", "team-spaces"));
            builder.UseSetting("foundry:decisions:directory", Path.Combine(folder, "decisions"));
            builder.UseSetting("foundry:partner-issuers:test-network", "true");
            builder.UseSetting("FOUNDRY_OIDC_AUTH_SERVER_URL", issuer);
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
    private sealed class WarningsKept : ILoggerProvider, ILogger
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
