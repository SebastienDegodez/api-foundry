using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Web;
using Foundry.Api.Security;
using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The server-side sign-in of the web page with GitHub (PRD-access A1.1, A1.2, A1.6): Foundry is an OAuth client of
/// GitHub (an OAuth app or a GitHub App), its secret read from a file; the identity is GitHub's numeric id, the name, the
/// primary verified e-mail, and as groups the teams <c>organisation/team</c> of the admitted organisations only. A
/// person in none of them is not signed in. Without a refresh token, Foundry reads the identity again every five minutes:
/// a person who left the admitted organisations, or whose token GitHub revoked, is signed out. The GitHub of these tests
/// is a stand-in that answers as github.com does.
/// </summary>
public sealed class GitHubSignInTest
{
    /// <summary>The clock of the host starts now: the cookies it gives expire after the browser's own clock.</summary>
    private static DateTimeOffset Start => DateTimeOffset.UtcNow;

    [Fact]
    public async Task Nadia_signs_in_with_github_and_foundry_knows_her_by_her_github_id_with_the_teams_of_the_admitted_organisations()
    {
        var github = new GitHubStandIn();
        using var host = new GitHubHost(github, new FakeTimeProvider(Start));
        using var browser = Browser(host);

        var back = await SignInAsync(browser, github, "/catalogue?scope=mine");
        using var user = await browser.SendAsync(WithCsrf(HttpMethod.Get, "/bff/user"), TestContext.Current.CancellationToken);

        Assert.Equal("/catalogue?scope=mine", back);
        Assert.Equal(HttpStatusCode.OK, user.StatusCode);
        var person = await user.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal(
            ("4242", "Nadia Platform", "nadia@acme.example", "oauth2", "acme/payments-team"),
            (person.GetProperty("id").GetString(), person.GetProperty("name").GetString(), person.GetProperty("email").GetString(),
                person.GetProperty("provider").GetString(), string.Join(' ', person.GetProperty("groups").EnumerateArray().Select(group => group.GetString()))));
        Assert.Equal(["read:user", "user:email", "read:org"], github.Scopes);
        Assert.True(github.PkceChecked, "the code is exchanged with its PKCE verifier and the client's secret");
    }

    [Theory]
    [InlineData(true, HttpStatusCode.OK)]
    [InlineData(false, HttpStatusCode.Forbidden)]
    public async Task A_role_given_to_her_address_opens_the_team_space_once_github_verified_it(bool verified, HttpStatusCode expected)
    {
        var github = new GitHubStandIn { PrimaryVerified = verified };
        using var host = new GitHubHost(github, new FakeTimeProvider(Start));
        var space = new TeamSpaceId("checkout-team");
        await host.Services.GetRequiredService<IRoleJournalGateway>().RecordAsync(space, new RoleDecisionId(Guid.NewGuid()),
            new RoleDecision(new RoleChange(PersonEmail.Named("Nadia@acme.example")!, new RoleReplacement(null, SpaceRole.Reader)), new RoleTrace("Thomas", Start)),
            TestContext.Current.CancellationToken);
        using var browser = Browser(host);
        await SignInAsync(browser, github, "/");

        using var request = WithCsrf(HttpMethod.Get, "/api/team-space");
        request.Headers.Add("Foundry-Team-Space", space.Value);
        using var settings = await browser.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(expected, settings.StatusCode);
    }

    [Fact]
    public async Task A_person_in_none_of_the_admitted_organisations_is_sent_back_to_the_page_without_a_session()
    {
        var github = new GitHubStandIn { Organisations = ["elsewhere"], Teams = [("elsewhere", "core")] };
        using var host = new GitHubHost(github, new FakeTimeProvider(Start));
        using var browser = Browser(host);

        var back = await SignInAsync(browser, github, "/");
        using var user = await browser.SendAsync(WithCsrf(HttpMethod.Get, "/bff/user"), TestContext.Current.CancellationToken);

        Assert.Equal("/?login_error=access_denied", back);
        Assert.Equal(HttpStatusCode.Unauthorized, user.StatusCode);
    }

    [Fact]
    public async Task Foundry_reads_her_identity_again_after_five_minutes_and_signs_her_out_once_she_left_the_admitted_organisations()
    {
        var github = new GitHubStandIn();
        var clock = new FakeTimeProvider(Start);
        using var host = new GitHubHost(github, clock);
        using var browser = Browser(host);
        await SignInAsync(browser, github, "/");

        github.Teams = [("acme", "payments-team"), ("acme", "claims-team")];
        clock.Advance(TimeSpan.FromMinutes(4));
        var beforeFiveMinutes = await GroupsAsync(browser);
        clock.Advance(TimeSpan.FromMinutes(2));
        var afterFiveMinutes = await GroupsAsync(browser);
        github.Organisations = [];
        github.Teams = [];
        clock.Advance(TimeSpan.FromMinutes(6));
        using var gone = await browser.SendAsync(WithCsrf(HttpMethod.Get, "/bff/user"), TestContext.Current.CancellationToken);

        Assert.Equal(["acme/payments-team"], beforeFiveMinutes);
        Assert.Equal(["acme/claims-team", "acme/payments-team"], afterFiveMinutes.Order(StringComparer.Ordinal));
        Assert.Equal(HttpStatusCode.Unauthorized, gone.StatusCode);
    }

    [Fact]
    public async Task A_token_github_revoked_ends_the_session_at_the_next_reading()
    {
        var github = new GitHubStandIn();
        var clock = new FakeTimeProvider(Start);
        using var host = new GitHubHost(github, clock);
        using var browser = Browser(host);
        await SignInAsync(browser, github, "/");

        github.Revoked = true;
        clock.Advance(TimeSpan.FromMinutes(6));
        using var user = await browser.SendAsync(WithCsrf(HttpMethod.Get, "/bff/user"), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, user.StatusCode);
    }

    // GitHub down, over quota or cut off neither confirms nor refuses her: her session outlives the outage (A1.6).
    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable, null, null)]
    [InlineData(HttpStatusCode.TooManyRequests, null, null)]
    [InlineData(HttpStatusCode.Forbidden, "x-ratelimit-remaining", "0")]
    [InlineData(HttpStatusCode.Forbidden, "Retry-After", "60")]
    [InlineData(HttpStatusCode.Forbidden, null, null, "{\"message\":\"You have exceeded a secondary rate limit\"}")]
    [InlineData(HttpStatusCode.OK, null, null, "<html>Unicorn!</html>")]
    [InlineData(null, null, null)]
    public async Task A_github_that_does_not_answer_for_now_ends_no_session(HttpStatusCode? status, string? header, string? value, string body = "")
    {
        var github = new GitHubStandIn();
        var clock = new FakeTimeProvider(Start);
        using var host = new GitHubHost(github, clock);
        using var browser = Browser(host);
        await SignInAsync(browser, github, "/");

        github.Outage = () => Outage(status, header, value, body);
        clock.Advance(TimeSpan.FromMinutes(6));
        using var during = await browser.SendAsync(WithCsrf(HttpMethod.Get, "/bff/user"), TestContext.Current.CancellationToken);
        github.Outage = null;
        var after = await GroupsAsync(browser);

        Assert.Equal((HttpStatusCode.ServiceUnavailable, TimeSpan.FromSeconds(5)), (during.StatusCode, during.Headers.RetryAfter?.Delta));
        Assert.Equal("IdentityProviderUnavailable", (await during.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken)).GetProperty("reason").GetString());
        Assert.Equal(["acme/payments-team"], after);
    }

    [Fact]
    public async Task A_github_that_forbids_the_token_ends_the_session()
    {
        var github = new GitHubStandIn();
        var clock = new FakeTimeProvider(Start);
        using var host = new GitHubHost(github, clock);
        using var browser = Browser(host);
        await SignInAsync(browser, github, "/");

        github.Outage = () => Outage(HttpStatusCode.Forbidden, "x-ratelimit-remaining", "4999");
        clock.Advance(TimeSpan.FromMinutes(6));
        using var user = await browser.SendAsync(WithCsrf(HttpMethod.Get, "/bff/user"), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, user.StatusCode);
    }

    [Fact]
    public async Task She_signs_out_while_github_does_not_answer()
    {
        var github = new GitHubStandIn();
        var clock = new FakeTimeProvider(Start);
        using var host = new GitHubHost(github, clock);
        using var browser = Browser(host);
        await SignInAsync(browser, github, "/");
        using var user = await browser.SendAsync(WithCsrf(HttpMethod.Get, "/bff/user"), TestContext.Current.CancellationToken);
        var logoutUrl = (await user.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken)).GetProperty("logoutUrl").GetString()!;

        github.Outage = () => Outage(HttpStatusCode.ServiceUnavailable, null, null);
        clock.Advance(TimeSpan.FromMinutes(6));
        using var signedOut = await browser.PostAsync(logoutUrl, null, TestContext.Current.CancellationToken);
        github.Outage = null;
        using var after = await browser.SendAsync(WithCsrf(HttpMethod.Get, "/bff/user"), TestContext.Current.CancellationToken);

        Assert.Equal((HttpStatusCode.Redirect, HttpStatusCode.Unauthorized), (signedOut.StatusCode, after.StatusCode));
    }

    // A1.7: the administrator reads the GitHub she signed in at, the organisations admitted and her teams in them, and nothing secret.
    [Theory]
    [InlineData("https://github.com/")]
    [InlineData("https://git.acme.example/")]
    public async Task An_administrator_reads_the_admitted_organisations_and_her_teams_in_them(string address)
    {
        var github = new GitHubStandIn(address) { Teams = [("acme", "platform"), ("acme", "payments"), ("other-org", "core")] };
        using var host = new GitHubHost(github, new FakeTimeProvider(Start), administrators: "acme/platform");
        using var browser = Browser(host);
        await SignInAsync(browser, github, "/");

        using var answer = await browser.SendAsync(WithCsrf(HttpMethod.Get, "/api/admin/identity-provider"), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        Assert.Equal(
            $$$"""{"provider":{"kind":"github","address":"{{{address}}}","organisations":["acme","partners"]},"person":{"id":"4242","name":"Nadia Platform","email":"nadia@acme.example","groups":["acme/platform","acme/payments"]}}""",
            await answer.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    // A6.1: the page creates a token with its session, never without X-CSRF; the token then opens the API through the scheme the entry point
    // picks itself, and what GitHub says next of its person closes it once they come back to the page.
    [Fact]
    public async Task She_creates_a_personal_token_with_her_session_and_it_follows_what_github_last_said_of_her()
    {
        var github = new GitHubStandIn();
        var clock = new FakeTimeProvider(Start);
        using var host = new GitHubHost(github, clock);
        var space = new TeamSpaceId("checkout");
        await host.Services.GetRequiredService<IRoleJournalGateway>().RecordAsync(space, new RoleDecisionId(Guid.NewGuid()),
            new RoleDecision(new RoleChange(GroupName.Named("acme/payments-team")!, new RoleReplacement(null, SpaceRole.Contributor)), new RoleTrace("Thomas", Start)),
            TestContext.Current.CancellationToken);
        using var browser = Browser(host);
        await SignInAsync(browser, github, "/");
        var signedInAt = clock.GetUtcNow();

        using var forged = await CreateTokenAsync(browser, new HttpRequestMessage(HttpMethod.Post, "/api/my-tokens"));
        clock.Advance(TimeSpan.FromMinutes(1));
        using var created = await CreateTokenAsync(browser, WithCsrf(HttpMethod.Post, "/api/my-tokens"));
        var answer = await created.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        var token = answer.GetProperty("token").GetString()!;
        var opened = await CallAsync(host, token);
        github.Teams = [("acme", "other")];
        clock.Advance(TimeSpan.FromMinutes(6));
        var stillOpened = await CallAsync(host, token);
        await GroupsAsync(browser);
        var closed = await CallAsync(host, token);

        Assert.Equal((HttpStatusCode.Unauthorized, HttpStatusCode.Created), (forged.StatusCode, created.StatusCode));
        Assert.Equal(signedInAt, answer.GetProperty("groupsReadAt").GetDateTimeOffset());
        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.Unauthorized), (opened.Status, stillOpened.Status, closed.Status));
        Assert.Equal("Bearer", closed.Challenge);
        Assert.Equal(HttpStatusCode.Unauthorized, (await CallAsync(host, token, "/bff/user")).Status);
        Assert.Equal(HttpStatusCode.Unauthorized, (await CallAsync(host, "foundry_pat_unknown")).Status);
    }

    // A6.1: number 4242 of github.com and number 4242 of a GitHub Enterprise Server are two people: an instance that goes from one to the
    // other keeping its state shows the second none of the tokens of the first, and gives these tokens nothing of the second.
    [Fact]
    public async Task The_same_number_at_another_github_is_another_person_with_none_of_the_former_tokens()
    {
        var state = Directory.CreateTempSubdirectory("foundry-github-state-").FullName;
        var clock = new FakeTimeProvider(Start);
        GitHubStandIn github = new(), enterprise = new("https://git.acme.example/") { Teams = [("acme", "claims-team")] };
        using var before = new GitHubHost(github, clock, state);
        foreach (var team in new[] { "acme/payments-team", "acme/claims-team" })
        {
            await before.Services.GetRequiredService<IRoleJournalGateway>().RecordAsync(new TeamSpaceId(team == "acme/claims-team" ? "claims" : "checkout"), new RoleDecisionId(Guid.NewGuid()),
                new RoleDecision(new RoleChange(GroupName.Named(team)!, new RoleReplacement(null, SpaceRole.Contributor)), new RoleTrace("Thomas", Start)), TestContext.Current.CancellationToken);
        }

        using var hers = Browser(before);
        await SignInAsync(hers, github, "/");
        using var created = await CreateTokenAsync(hers, WithCsrf(HttpMethod.Post, "/api/my-tokens"));
        var token = (await created.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken)).GetProperty("token").GetString()!;
        clock.Advance(TimeSpan.FromMinutes(1));
        using var after = new GitHubHost(enterprise, clock, state);
        using var someoneElse = Browser(after);
        await SignInAsync(someoneElse, enterprise, "/");

        using var listed = await someoneElse.SendAsync(WithCsrf(HttpMethod.Get, "/api/my-tokens"), TestContext.Current.CancellationToken);
        var list = await listed.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        var former = await CallAsync(after, token);

        Assert.Equal((HttpStatusCode.Created, HttpStatusCode.OK), (created.StatusCode, listed.StatusCode));
        Assert.Equal((0, JsonValueKind.Null), (list.GetProperty("tokens").GetArrayLength(), list.GetProperty("groupsReadAt").ValueKind));
        Assert.Equal(HttpStatusCode.OK, former.Status); // still the person of github.com, in the team that opens checkout
    }

    private static async Task<HttpResponseMessage> CreateTokenAsync(HttpClient browser, HttpRequestMessage request)
    {
        using (request)
        {
            request.Content = JsonContent.Create(new { name = "poste de Nadia", space = "checkout", permission = "reading", days = 30 });
            return await browser.SendAsync(request, TestContext.Current.CancellationToken);
        }
    }

    /// <summary>A call with this token alone, by the command line.</summary>
    private static async Task<(HttpStatusCode Status, string? Challenge)> CallAsync(GitHubHost host, string token, string route = "/api/portal/catalogue")
    {
        using var cli = Browser(host);
        using var request = WithCsrf(HttpMethod.Get, route);
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        using var response = await cli.SendAsync(request, TestContext.Current.CancellationToken);
        return (response.StatusCode, response.Headers.WwwAuthenticate.ToString() is { Length: > 0 } challenge ? challenge : null);
    }

    /// <summary>An answer of this status with this header; no status, a connection cut.</summary>
    private static HttpResponseMessage Outage(HttpStatusCode? status, string? header, string? value, string body = "")
    {
        var answer = new HttpResponseMessage(status ?? throw new HttpRequestException("connection reset")) { Content = new StringContent(body) };
        if (header is not null)
        {
            answer.Headers.Add(header, value);
        }

        return answer;
    }

    [Fact]
    public async Task Signing_out_ends_the_session_in_foundry_only_and_goes_home()
    {
        var github = new GitHubStandIn();
        using var host = new GitHubHost(github, new FakeTimeProvider(Start));
        using var browser = Browser(host);
        await SignInAsync(browser, github, "/");
        using var user = await browser.SendAsync(WithCsrf(HttpMethod.Get, "/bff/user"), TestContext.Current.CancellationToken);
        var logoutUrl = (await user.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken)).GetProperty("logoutUrl").GetString()!;

        using var signedOut = await browser.PostAsync(logoutUrl, null, TestContext.Current.CancellationToken);
        using var after = await browser.SendAsync(WithCsrf(HttpMethod.Get, "/bff/user"), TestContext.Current.CancellationToken);
        using var backChannel = await browser.PostAsync(BackChannelLogout.Path, new FormUrlEncodedContent([]), TestContext.Current.CancellationToken);

        Assert.Equal((HttpStatusCode.Redirect, "/"), (signedOut.StatusCode, signedOut.Headers.Location!.OriginalString));
        Assert.Equal(HttpStatusCode.Unauthorized, after.StatusCode);
        Assert.NotEqual(HttpStatusCode.OK, backChannel.StatusCode);
    }

    [Fact]
    public void GitHub_without_its_secret_or_its_admitted_organisations_stops_the_start_naming_the_setting()
    {
        var folder = Directory.CreateTempSubdirectory("foundry-github-").FullName;
        var secret = Path.Combine(folder, "secret");
        File.WriteAllText(secret, "github-secret");
        string? Settings(string name, bool withSecret, bool withOrganisations) => name switch
        {
            "FOUNDRY_BFF_PROVIDER" => "github",
            "FOUNDRY_BFF_CLIENT_ID" => "Iv1.foundry",
            "FOUNDRY_BFF_CLIENT_SECRET_FILE" => withSecret ? secret : null,
            "FOUNDRY_BFF_GITHUB_ORGANIZATIONS" => withOrganisations ? "acme" : null,
            _ => null,
        };

        var withoutSecret = Assert.Throws<ArgumentException>(() => GitHubSignIn.SettingsOf(name => Settings(name, false, true)));
        var withoutOrganisations = Assert.Throws<ArgumentException>(() => GitHubSignIn.SettingsOf(name => Settings(name, true, false)));
        var enterprise = GitHubSignIn.SettingsOf(name => name == "FOUNDRY_BFF_GITHUB_URL" ? "https://git.acme.example/" : Settings(name, true, true));

        Assert.StartsWith("FOUNDRY_BFF_CLIENT_SECRET_FILE", withoutSecret.Message, StringComparison.Ordinal);
        Assert.StartsWith("FOUNDRY_BFF_GITHUB_ORGANIZATIONS", withoutOrganisations.Message, StringComparison.Ordinal);
        Assert.Equal(
            ("https://git.acme.example/login/oauth/authorize", "https://git.acme.example/api/v3/"),
            (enterprise!.AuthorizationEndpoint, enterprise.Api.ToString()));
    }

    private static HttpClient Browser(GitHubHost host) =>
        host.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false, HandleCookies = true });

    private static HttpRequestMessage WithCsrf(HttpMethod method, string path)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Add(BrowserSession.CsrfHeader, "1");
        return request;
    }

    /// <summary>Signs in as a browser does: Foundry sends it to GitHub, which sends it back with a code and the state.</summary>
    private static async Task<string> SignInAsync(HttpClient browser, GitHubStandIn github, string returnUrl)
    {
        var cancellation = TestContext.Current.CancellationToken;
        using var login = await browser.GetAsync("/bff/login?returnUrl=" + Uri.EscapeDataString(returnUrl), cancellation);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        var authorize = login.Headers.Location!;
        Assert.Equal(github.Address + "login/oauth/authorize", authorize.GetLeftPart(UriPartial.Path));
        var query = HttpUtility.ParseQueryString(authorize.Query);
        github.Authorized(query["scope"]!, query["code_challenge"]!);
        var callback = new Uri(query["redirect_uri"]!);
        using var back = await browser.GetAsync($"{callback.AbsolutePath}?code={GitHubStandIn.Code}&state={Uri.EscapeDataString(query["state"]!)}", cancellation);
        Assert.Equal(HttpStatusCode.Redirect, back.StatusCode);
        return back.Headers.Location!.OriginalString;
    }

    private static async Task<string[]> GroupsAsync(HttpClient browser)
    {
        using var user = await browser.SendAsync(WithCsrf(HttpMethod.Get, "/bff/user"), TestContext.Current.CancellationToken);
        user.EnsureSuccessStatusCode();
        var person = await user.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        return [.. person.GetProperty("groups").EnumerateArray().Select(group => group.GetString()!)];
    }

    /// <summary>The host with GitHub as the provider of the web page: admitted organisation <c>acme</c>, a secret in a file.</summary>
    private sealed class GitHubHost(GitHubStandIn github, TimeProvider clock, string? state = null, string administrators = "foundry-admins") : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.WitnessTheContract();
            var folder = Directory.CreateTempSubdirectory("foundry-github-").FullName;
            var secret = Path.Combine(folder, "client.secret");
            File.WriteAllText(secret, GitHubStandIn.Secret + "\n");
            var cookieKey = Path.Combine(folder, "cookie.key");
            File.WriteAllText(cookieKey, Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(64)));
            builder.UseSetting("foundry:otlp:http:port", "0");
            builder.UseSetting("foundry:otlp:grpc:port", "0");
            builder.UseSetting("foundry:traffic:tokens-path", Path.Combine(AppContext.BaseDirectory, "Simulations", "traffic", "tokens.properties"));
            builder.UseSetting("foundry:team-spaces:directory", Path.Combine(AppContext.BaseDirectory, "Simulations", "team-spaces"));
            builder.UseSetting("foundry:decisions:directory", state ?? Path.Combine(folder, "decisions"));
            builder.UseSetting("FOUNDRY_BFF_GITHUB_URL", github.Address);
            builder.UseSetting("foundry:admin:group", administrators);
            builder.UseSetting("FOUNDRY_BFF_PROVIDER", "github");
            builder.UseSetting("FOUNDRY_BFF_CLIENT_ID", GitHubStandIn.Client);
            builder.UseSetting("FOUNDRY_BFF_CLIENT_SECRET_FILE", secret);
            builder.UseSetting("FOUNDRY_BFF_GITHUB_ORGANIZATIONS", "acme, partners");
            builder.UseSetting("FOUNDRY_BFF_COOKIE_KEY_FILE", cookieKey);
            builder.ConfigureTestServices(services =>
            {
                services.Replace(ServiceDescriptor.Singleton(clock));
                services.Configure<OAuthOptions>(BrowserSession.SignInScheme, options => options.BackchannelHttpHandler = github);
            });
        }
    }

    /// <summary>
    /// GitHub as Foundry calls it: the code exchange (form, client secret, PKCE verifier) and the REST API with the access
    /// token. Nadia is GitHub user 4242, member of acme with its team payments-team, and of other-org with its team core.
    /// </summary>
    private sealed class GitHubStandIn(string address = "https://github.com/") : HttpMessageHandler
    {
        /// <summary>Where people sign in: github.com, or a GitHub Enterprise Server, which answers its API under <c>/api/v3</c>.</summary>
        public string Address => address;

        public const string Client = "Iv1.foundry";
        public const string Secret = "github-client-secret";
        public const string Code = "the-code";
        private const string AccessToken = "gho_nadia";

        private string? challenge;

        public string[] Organisations { get; set; } = ["acme", "other-org"];

        public (string Organisation, string Team)[] Teams { get; set; } = [("acme", "payments-team"), ("other-org", "core")];

        public bool Revoked { get; set; }

        public bool PrimaryVerified { get; set; } = true;

        /// <summary>What GitHub answers everything with while it is out of service; none in service.</summary>
        public Func<HttpResponseMessage>? Outage { get; set; }

        public string[] Scopes { get; private set; } = [];

        public bool PkceChecked { get; private set; }

        public void Authorized(string scope, string codeChallenge)
        {
            Scopes = scope.Split(' ');
            challenge = codeChallenge;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (Outage is { } outage)
            {
                return outage();
            }

            var api = address == "https://github.com/" ? "https://api.github.com" : address + "api/v3";
            var path = request.RequestUri!.AbsoluteUri.StartsWith(api, StringComparison.Ordinal) ? request.RequestUri.GetLeftPart(UriPartial.Path)[api.Length..] : null;
            if (request.Method == HttpMethod.Post && request.RequestUri.GetLeftPart(UriPartial.Path) == address + "login/oauth/access_token")
            {
                var form = HttpUtility.ParseQueryString(await request.Content!.ReadAsStringAsync(cancellationToken));
                var verifier = form["code_verifier"] ?? string.Empty;
                var expected = Microsoft.IdentityModel.Tokens.Base64UrlEncoder.Encode(System.Security.Cryptography.SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
                PkceChecked = form["code"] == Code && form["client_id"] == Client && form["client_secret"] == Secret && expected == challenge;
                return PkceChecked
                    ? Json(new JsonObject { ["access_token"] = AccessToken, ["token_type"] = "bearer", ["scope"] = "read:org,read:user,user:email" })
                    : Json(new JsonObject { ["error"] = "bad_verification_code" });
            }

            if (path is null || Revoked || request.Headers.Authorization?.ToString() != "Bearer " + AccessToken)
            {
                return new HttpResponseMessage(HttpStatusCode.Unauthorized) { Content = new StringContent("{\"message\":\"Bad credentials\"}") };
            }

            return path switch
            {
                "/user" => Json(new JsonObject { ["id"] = 4242, ["login"] = "nadia-p", ["name"] = "Nadia Platform", ["email"] = null }),
                "/user/emails" => Json(new JsonArray(
                    new JsonObject { ["email"] = "nadia@old.example", ["primary"] = false, ["verified"] = true },
                    new JsonObject { ["email"] = "nadia@acme.example", ["primary"] = true, ["verified"] = PrimaryVerified })),
                "/user/orgs" => Json(new JsonArray([.. Organisations.Select(organisation => (JsonNode)new JsonObject { ["login"] = organisation })])),
                "/user/teams" => Json(new JsonArray([.. Teams.Select(team => (JsonNode)new JsonObject
                {
                    ["slug"] = team.Team,
                    ["organization"] = new JsonObject { ["login"] = team.Organisation },
                })])),
                _ => new HttpResponseMessage(HttpStatusCode.NotFound),
            };
        }

        private static HttpResponseMessage Json(JsonNode body) =>
            new(HttpStatusCode.OK) { Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json") };
    }
}
