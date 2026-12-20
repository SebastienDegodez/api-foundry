using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using DotNet.Testcontainers.Builders;
using Foundry.Api.Security;
using Foundry.IntegrationTest.Containers;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The server-side sign-in of the web page (PRD-access A1.5), against the <c>foundry</c> realm of the shared Keycloak: the
/// code flow runs in Foundry, client <c>foundry-bff</c> authenticated by <c>private_key_jwt</c> with the key this test
/// registers; the browser keeps only the session cookie, which signs a request in with <c>X-CSRF: 1</c> only. Bearer
/// tokens stay accepted beside it. Nadia belongs to payments-team.
/// </summary>
public sealed partial class BrowserSessionTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private const string Client = "foundry-bff";

    /// <summary>The origin of the Microcks that embeds the element (<c>FOUNDRY_HOST_ORIGINS</c>).</summary>
    private const string MicrocksOrigin = "https://microcks.example";

    private static readonly RSA Key = RSA.Create(2048);

    /// <summary>The key of the session cookie every replica of a test is given (outside PostgreSQL it comes from the configuration).</summary>
    private static readonly string CookieKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
    private static readonly SemaphoreSlim Registration = new(1, 1);
    private static bool registered;

    [Fact]
    public async Task Nadia_signs_in_on_the_server_comes_back_to_her_page_and_her_cookie_opens_the_api_of_her_team_space()
    {
        using var host = await HostAsync();
        using var browser = Browser(host);

        var back = await SignInAsync(browser, "nadia", "/catalogue?scope=mine");
        using var user = await browser.SendAsync(WithCsrf(HttpMethod.Get, "/bff/user"), TestContext.Current.CancellationToken);
        using var traffic = await browser.SendAsync(WithCsrf(HttpMethod.Get, "/api/traffic"), TestContext.Current.CancellationToken);

        Assert.Equal("/catalogue?scope=mine", back);
        Assert.Equal(HttpStatusCode.OK, user.StatusCode);
        var person = await user.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal(
            ("Nadia Platform", "payments-team", "oidc", true),
            (person.GetProperty("name").GetString(), person.GetProperty("groups")[0].GetString(), person.GetProperty("provider").GetString(),
                person.GetProperty("logoutUrl").GetString()!.StartsWith("/bff/logout?sid=", StringComparison.Ordinal)));
        Assert.DoesNotContain("token", await user.Content.ReadAsStringAsync(TestContext.Current.CancellationToken), StringComparison.OrdinalIgnoreCase);
        Assert.Equal(HttpStatusCode.OK, traffic.StatusCode);
    }

    [Fact]
    public async Task Foundry_reaching_the_provider_at_another_address_than_its_issuer_signs_in_with_the_issuer_the_provider_announces()
    {
        // As in the compose sample: Foundry reaches Keycloak as keycloak:8080, which announces the issuer the browser sees.
        var issuer = new Uri(Realm());
        using var host = await HostAsync(realm: "http://provider.internal/realms/foundry", providerChannel: new ToAddress(issuer));
        using var browser = Browser(host);

        var back = await SignInAsync(browser, "nadia", "/");
        using var user = await browser.SendAsync(WithCsrf(HttpMethod.Get, "/bff/user"), TestContext.Current.CancellationToken);

        Assert.Equal("/", back);
        Assert.Equal(HttpStatusCode.OK, user.StatusCode);
    }

    [Fact]
    public async Task The_cookie_one_replica_gives_opens_the_other_given_the_same_configured_key_and_the_storage_they_share()
    {
        var shared = Directory.CreateTempSubdirectory("foundry-bff-shared-").FullName;
        using var first = await HostAsync(shared);
        using var second = await HostAsync(shared);
        using var browser = Browser(first);
        var (_, cookie) = await SignedInAsync(browser, "nadia", "/");
        using var other = second.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        using var request = WithCsrf(HttpMethod.Get, "/bff/user");
        request.Headers.Add("Cookie", cookie);

        using var user = await other.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, user.StatusCode);
        Assert.False(Directory.Exists(Path.Combine(shared, ".browser-session", "keys")));
        Assert.NotEmpty(Directory.GetFiles(Path.Combine(shared, ".browser-session", "sessions")));
    }

    [Fact]
    public async Task The_cookie_alone_without_x_csrf_signs_nothing_in_and_no_session_answers_401_never_a_redirection()
    {
        using var host = await HostAsync();
        using var browser = Browser(host);
        using var anonymous = await browser.GetAsync("/api/traffic", TestContext.Current.CancellationToken);
        using var nobody = await browser.SendAsync(WithCsrf(HttpMethod.Get, "/bff/user"), TestContext.Current.CancellationToken);
        await SignInAsync(browser, "nadia", "/");

        using var forgedFromAnotherSite = await browser.GetAsync("/api/traffic", TestContext.Current.CancellationToken);
        using var userWithoutHeader = await browser.GetAsync("/bff/user", TestContext.Current.CancellationToken);

        Assert.Equal(
            (HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized),
            (anonymous.StatusCode, nobody.StatusCode, forgedFromAnotherSite.StatusCode, userWithoutHeader.StatusCode));
    }

    [Fact]
    public async Task A_bearer_token_still_opens_the_api_beside_the_session_but_has_no_session_of_its_own()
    {
        using var host = await HostAsync();
        using var cli = host.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        cli.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await BearerOfAsync("nadia"));

        using var traffic = await cli.GetAsync("/api/traffic", TestContext.Current.CancellationToken);
        using var user = await cli.SendAsync(WithCsrf(HttpMethod.Get, "/bff/user"), TestContext.Current.CancellationToken);

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.Unauthorized), (traffic.StatusCode, user.StatusCode));
    }

    [Theory]
    [InlineData("Sec-Fetch-Site", "same-origin")]
    [InlineData("Sec-Fetch-Mode", "cors")]
    [InlineData("Origin", "https://localhost")]
    [InlineData("Origin", "https://elsewhere.example")]
    public async Task A_bearer_token_a_browser_sends_is_refused_the_page_signs_in_with_its_session(string header, string value)
    {
        using var host = await HostAsync();
        using var page = host.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        page.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await BearerOfAsync("nadia"));
        page.DefaultRequestHeaders.Add(header, value);

        using var traffic = await page.GetAsync("/api/traffic", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, traffic.StatusCode);
    }

    [Fact]
    public async Task Microcks_embedding_the_element_still_calls_with_its_bearer_token_from_its_own_origin()
    {
        using var host = await HostAsync();
        using var microcks = host.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        microcks.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await BearerOfAsync("nadia"));
        microcks.DefaultRequestHeaders.Add("Origin", MicrocksOrigin);
        microcks.DefaultRequestHeaders.Add("Sec-Fetch-Site", "cross-site");

        using var traffic = await microcks.GetAsync("/api/traffic", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, traffic.StatusCode);
    }

    [Theory]
    [InlineData("https://elsewhere.example/")]
    [InlineData("//elsewhere.example/")]
    [InlineData("/\\elsewhere.example/")]
    [InlineData("catalogue")]
    public async Task The_sign_in_comes_back_only_to_a_page_of_foundry(string returnUrl)
    {
        using var host = await HostAsync();
        using var browser = Browser(host);

        using var login = await browser.GetAsync("/bff/login?returnUrl=" + Uri.EscapeDataString(returnUrl), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, login.StatusCode);
    }

    [Fact]
    public async Task The_sign_out_names_its_session_ends_it_in_foundry_and_sends_nadia_to_keycloak_to_end_hers()
    {
        using var host = await HostAsync();
        using var browser = Browser(host);
        await SignInAsync(browser, "nadia", "/");
        using var user = await browser.SendAsync(WithCsrf(HttpMethod.Get, "/bff/user"), TestContext.Current.CancellationToken);
        var logout = (await user.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken)).GetProperty("logoutUrl").GetString()!;

        using var forged = await browser.PostAsync("/bff/logout?sid=0000", null, TestContext.Current.CancellationToken);
        using var signedOut = await browser.PostAsync(logout, null, TestContext.Current.CancellationToken);
        using var after = await browser.SendAsync(WithCsrf(HttpMethod.Get, "/bff/user"), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, forged.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, signedOut.StatusCode);
        Assert.StartsWith(Realm() + "/protocol/openid-connect/logout?", signedOut.Headers.Location!.ToString(), StringComparison.Ordinal);
        Assert.Contains("id_token_hint=", signedOut.Headers.Location!.Query, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.Unauthorized, after.StatusCode);
    }

    [Fact]
    public async Task The_session_stays_in_foundry_the_cookie_only_names_it_and_a_cookie_kept_after_the_sign_out_opens_nothing()
    {
        using var host = await HostAsync();
        using var browser = Browser(host);
        var (_, cookie) = await SignedInAsync(browser, "nadia", "/");
        using var user = await browser.SendAsync(WithCsrf(HttpMethod.Get, "/bff/user"), TestContext.Current.CancellationToken);
        var logout = (await user.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken)).GetProperty("logoutUrl").GetString()!;
        using var thief = host.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });

        using var signedOut = await browser.PostAsync(logout, null, TestContext.Current.CancellationToken);
        using var replayed = WithCsrf(HttpMethod.Get, "/bff/user");
        replayed.Headers.Add("Cookie", cookie);
        using var after = await thief.SendAsync(replayed, TestContext.Current.CancellationToken);

        // A cookie that carried the tokens would weigh several kilobytes, cut in chunks; one that names the session does not.
        Assert.True(cookie.Length < 1024, $"the cookie weighs {cookie.Length} characters: {cookie[..Math.Min(cookie.Length, 80)]}");
        Assert.DoesNotContain("C1=", cookie, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.Unauthorized, after.StatusCode);
    }

    [Fact]
    public async Task A_group_taken_away_at_the_provider_applies_to_the_page_at_the_next_renewal_of_its_session()
    {
        using var host = await HostAsync();
        using var browser = Browser(host);
        var rita = await NewPersonAsync("payments-team");
        await SignInAsync(browser, rita.Name, "/");
        var before = await GroupsAsync(browser);

        using var admin = await AdminAsync();
        var group = (await admin.GetFromJsonAsync<JsonArray>(new Uri("admin/realms/foundry/groups?search=payments-team", UriKind.Relative), TestContext.Current.CancellationToken))![0]!["id"];
        (await admin.DeleteAsync(new Uri($"admin/realms/foundry/users/{rita.Id}/groups/{group}", UriKind.Relative), TestContext.Current.CancellationToken)).EnsureSuccessStatusCode();
        var after = await GroupsAsync(browser);

        Assert.Equal(["payments-team"], before);
        Assert.Empty(after);
    }

    [Fact]
    public async Task A_session_ended_at_the_provider_ends_the_page_s_session_at_its_next_renewal()
    {
        using var host = await HostAsync();
        using var browser = Browser(host);
        var rita = await NewPersonAsync("payments-team");
        await SignInAsync(browser, rita.Name, "/");

        using var admin = await AdminAsync();
        (await admin.PostAsync(new Uri($"admin/realms/foundry/users/{rita.Id}/logout", UriKind.Relative), null, TestContext.Current.CancellationToken)).EnsureSuccessStatusCode();
        using var traffic = await browser.SendAsync(WithCsrf(HttpMethod.Get, "/api/traffic"), TestContext.Current.CancellationToken);
        using var user = await browser.SendAsync(WithCsrf(HttpMethod.Get, "/bff/user"), TestContext.Current.CancellationToken);

        Assert.Equal((HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized), (traffic.StatusCode, user.StatusCode));
    }

    [Fact]
    public async Task A_session_the_provider_ends_is_removed_from_foundry_at_once_by_its_back_channel_logout_a_forged_or_replayed_one_is_refused()
    {
        // Keycloak posts the logout token of foundry-bff to bff-backchannel, a stand-in that keeps every body it receives:
        // the test then hands the token to Foundry, as Keycloak would. The other tests leave the client without that
        // address, so their sign-outs wait for no back channel.
        await using var backChannel = new ContainerBuilder(BackChannelImage)
            .WithNetwork(infrastructure.Network)
            .WithNetworkAliases("bff-backchannel")
            .WithCommand("python3", "-c", BackChannelStandIn)
            .WithWaitStrategy(Wait.ForUnixContainer().UntilMessageIsLogged("listening"))
            .Build();
        await backChannel.StartAsync(TestContext.Current.CancellationToken);
        await using var _ = await BackChannelLogoutToAsync("http://bff-backchannel:8080/");
        var decisions = Directory.CreateTempSubdirectory("foundry-bff-backchannel-").FullName;
        using var host = await HostAsync(decisions);
        using var browser = Browser(host);
        var rita = await NewPersonAsync("payments-team");
        await SignInAsync(browser, rita.Name, "/");
        var sessions = Path.Combine(decisions, ".browser-session", "sessions");
        var keptBefore = Directory.GetFiles(sessions).Length;

        using var admin = await AdminAsync();
        (await admin.PostAsync(new Uri($"admin/realms/foundry/users/{rita.Id}/logout", UriKind.Relative), null, TestContext.Current.CancellationToken)).EnsureSuccessStatusCode();
        var logoutToken = await LogoutTokenOfAsync(backChannel, rita.Id);
        using var forged = await browser.PostAsync(BackChannelLogout.Path, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["logout_token"] = logoutToken[..logoutToken.LastIndexOf('.')] + ".c2lnbmVk",
        }), TestContext.Current.CancellationToken);
        using var ended = await browser.PostAsync(BackChannelLogout.Path, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["logout_token"] = logoutToken,
        }), TestContext.Current.CancellationToken);

        var left = Directory.GetFiles(sessions).Length;
        using var replayed = await browser.PostAsync(BackChannelLogout.Path, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["logout_token"] = logoutToken,
        }), TestContext.Current.CancellationToken);

        Assert.True(keptBefore > 0, "the session is kept in Foundry's storage once signed in");
        Assert.Equal((HttpStatusCode.BadRequest, HttpStatusCode.OK, HttpStatusCode.BadRequest), (forged.StatusCode, ended.StatusCode, replayed.StatusCode));
        Assert.Equal(1, left); // only the identifier of the logout token, remembered against a replay
    }

    [Fact]
    public void The_client_of_the_web_page_without_its_key_or_without_an_issuer_stops_the_start_naming_the_setting()
    {
        var withoutKey = Assert.Throws<ArgumentException>(() => BrowserSession.SettingsOf(
            name => name == "FOUNDRY_BFF_CLIENT_ID" ? Client : null, Realm()));
        var withoutIssuer = Assert.Throws<ArgumentException>(() => BrowserSession.SettingsOf(
            name => name == "FOUNDRY_BFF_CLIENT_ID" ? Client : null, null));
        var unreadable = Assert.Throws<ArgumentException>(() => ClientKey.Read(Path.Combine(AppContext.BaseDirectory, "no-such-key.pem")));

        Assert.StartsWith("FOUNDRY_BFF_CLIENT_KEY_FILE", withoutKey.Message, StringComparison.Ordinal);
        Assert.Contains("FOUNDRY_OIDC_AUTH_SERVER_URL", withoutIssuer.Message, StringComparison.Ordinal);
        Assert.StartsWith("FOUNDRY_BFF_CLIENT_KEY_FILE", unreadable.Message, StringComparison.Ordinal);
        Assert.Null(BrowserSession.SettingsOf(_ => null, Realm()));
    }

    private string Realm() => new Uri(new Uri(infrastructure.Keycloak.GetBaseAddress()), "realms/foundry").ToString();

    private static HttpClient Browser(BrowserSessionHost host) =>
        host.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false, HandleCookies = true });

    private static HttpRequestMessage WithCsrf(HttpMethod method, string path)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Add(BrowserSession.CsrfHeader, "1");
        return request;
    }

    /// <summary>
    /// Signs <paramref name="user"/> in as a browser does: Foundry sends it to Keycloak, the login form is filled, Keycloak
    /// sends it back to Foundry, which answers with the page to come back to.
    /// </summary>
    private static async Task<string> SignInAsync(HttpClient browser, string user, string returnUrl) =>
        (await SignedInAsync(browser, user, returnUrl)).Back;

    /// <summary>Signs in as <see cref="SignInAsync"/> does: the page to come back to, and the session cookie as a browser sends it.</summary>
    private static async Task<(string Back, string Cookie)> SignedInAsync(HttpClient browser, string user, string returnUrl)
    {
        var cancellation = TestContext.Current.CancellationToken;
        using var login = await browser.GetAsync("/bff/login?returnUrl=" + Uri.EscapeDataString(returnUrl), cancellation);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        // Keycloak marks its cookies Secure, and the test reaches it over http: they are sent back by hand, as is.
        using var keycloak = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });
        using var page = await keycloak.GetAsync(login.Headers.Location, cancellation);
        var form = await page.Content.ReadAsStringAsync(cancellation);
        var action = WebUtility.HtmlDecode(FormAction().Match(form).Groups[1].Value);
        keycloak.DefaultRequestHeaders.Add("Cookie", string.Join("; ", page.Headers.GetValues("Set-Cookie").Select(cookie => cookie.Split(';')[0])));
        using var credentials = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["username"] = user,
            ["password"] = user + "-password",
            ["credentialId"] = string.Empty,
        });
        using var signedIn = await keycloak.PostAsync(new Uri(action), credentials, cancellation);
        // Keycloak answers with a page that posts the code back to Foundry (form_post): the code never shows in an address.
        var answer = await signedIn.Content.ReadAsStringAsync(cancellation);
        var callback = new Uri(WebUtility.HtmlDecode(PostedForm().Match(answer).Groups[1].Value));
        Assert.Equal("/bff/callback", callback.AbsolutePath);
        using var fields = new FormUrlEncodedContent(HiddenField().Matches(answer)
            .ToDictionary(field => field.Groups[1].Value, field => WebUtility.HtmlDecode(field.Groups[2].Value)));
        using var back = await browser.PostAsync(callback.PathAndQuery, fields, cancellation);
        Assert.Equal(HttpStatusCode.Redirect, back.StatusCode);
        var cookie = string.Join("; ", back.Headers.GetValues("Set-Cookie").Select(set => set.Split(';')[0]));
        return (back.Headers.Location!.OriginalString, cookie);
    }

    private async Task<string> BearerOfAsync(string user)
    {
        using var keycloak = new HttpClient();
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "password",
            ["client_id"] = "microcks-foundry",
            ["client_secret"] = "foundry-test-secret",
            ["username"] = user,
            ["password"] = user + "-password",
        });
        using var response = await keycloak.PostAsync(new Uri(Realm() + "/protocol/openid-connect/token"), form, TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return body.RootElement.GetProperty("access_token").GetString()!;
    }

    /// <summary>The host as the Helm chart starts it with the web page's client, its key written where the setting points.</summary>
    /// <summary>A replica, its state kept in <paramref name="decisions"/> (a folder of its own when none is given).</summary>
    private async Task<BrowserSessionHost> HostAsync(string? decisions = null, string? realm = null, HttpMessageHandler? providerChannel = null)
    {
        await RegisterTheKeyAsync();
        var folder = Directory.CreateTempSubdirectory("foundry-bff-").FullName;
        var file = Path.Combine(folder, "client.pem");
        await File.WriteAllTextAsync(file, Key.ExportPkcs8PrivateKeyPem(), TestContext.Current.CancellationToken);
        var cookieKey = Path.Combine(folder, "cookie.key");
        await File.WriteAllTextAsync(cookieKey, CookieKey, TestContext.Current.CancellationToken);
        return new BrowserSessionHost(realm ?? Realm(), file, cookieKey, decisions ?? Path.Combine(folder, "decisions"), providerChannel);
    }

    /// <summary>Gives the public half of <see cref="Key"/> to client <c>foundry-bff</c>, once per run, through the admin API.</summary>
    private async Task RegisterTheKeyAsync()
    {
        await Registration.WaitAsync(TestContext.Current.CancellationToken);
        try
        {
            if (registered)
            {
                return;
            }

            var cancellation = TestContext.Current.CancellationToken;
            using var admin = await AdminAsync();
            var clients = await admin.GetFromJsonAsync<JsonArray>(new Uri($"admin/realms/foundry/clients?clientId={Client}", UriKind.Relative), cancellation);
            var client = clients![0]!.AsObject();
            client["attributes"]!["jwks.string"] = Jwks();
            using var update = await admin.PutAsJsonAsync(new Uri($"admin/realms/foundry/clients/{client["id"]}", UriKind.Relative), client, cancellation);
            update.EnsureSuccessStatusCode();
            registered = true;
        }
        finally
        {
            Registration.Release();
        }
    }

    private static async Task<string[]> GroupsAsync(HttpClient browser)
    {
        using var user = await browser.SendAsync(WithCsrf(HttpMethod.Get, "/bff/user"), TestContext.Current.CancellationToken);
        user.EnsureSuccessStatusCode();
        var person = await user.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        return [.. person.GetProperty("groups").EnumerateArray().Select(group => group.GetString()!)];
    }

    private const string BackChannelImage = "python:3.13-alpine";

    /// <summary>An HTTP server that answers 200 to every POST and keeps its body as one line of <c>/tmp/bodies</c>.</summary>
    private const string BackChannelStandIn = """
        import http.server
        class Keep(http.server.BaseHTTPRequestHandler):
            def do_POST(self):
                body = self.rfile.read(int(self.headers['Content-Length'] or 0))
                with open('/tmp/bodies', 'ab') as bodies:
                    bodies.write(body + b'\n')
                self.send_response(200)
                self.end_headers()
        server = http.server.HTTPServer(('', 8080), Keep)
        print('listening', flush=True)
        server.serve_forever()
        """;

    /// <summary>
    /// Gives client <c>foundry-bff</c> the back-channel logout address <paramref name="address"/> until the result is
    /// disposed. The tests of this class run one at a time, the only ones that use this client.
    /// </summary>
    private async Task<IAsyncDisposable> BackChannelLogoutToAsync(string address)
    {
        await SetBackChannelLogoutAsync(address);
        return new Restore(() => SetBackChannelLogoutAsync(string.Empty));
    }

    private async Task SetBackChannelLogoutAsync(string address)
    {
        using var admin = await AdminAsync();
        var cancellation = CancellationToken.None;
        var clients = await admin.GetFromJsonAsync<JsonArray>(new Uri($"admin/realms/foundry/clients?clientId={Client}", UriKind.Relative), cancellation);
        var client = clients![0]!.AsObject();
        client["attributes"]!["backchannel.logout.url"] = address;
        client["attributes"]!["backchannel.logout.session.required"] = "true";
        using var update = await admin.PutAsJsonAsync(new Uri($"admin/realms/foundry/clients/{client["id"]}", UriKind.Relative), client, cancellation);
        update.EnsureSuccessStatusCode();
    }

    private sealed class Restore(Func<Task> restore) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync() => await restore();
    }

    /// <summary>The logout token Keycloak posted for <paramref name="person"/> (its <c>sub</c>), waiting for it a few seconds.</summary>
    private static async Task<string> LogoutTokenOfAsync(DotNet.Testcontainers.Containers.IContainer backChannel, string person)
    {
        for (var attempt = 0; attempt < 50; attempt++)
        {
            var bodies = await backChannel.ExecAsync(["sh", "-c", "cat /tmp/bodies 2>/dev/null || true"], TestContext.Current.CancellationToken);
            var token = bodies.Stdout.Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Select(body => Uri.UnescapeDataString(body.Replace('+', ' ')))
                .Where(body => body.StartsWith("logout_token=", StringComparison.Ordinal))
                .Select(body => body["logout_token=".Length..])
                .FirstOrDefault(token => SubjectOf(token) == person);
            if (token is not null)
            {
                return token;
            }

            await Task.Delay(200, TestContext.Current.CancellationToken);
        }

        throw new InvalidOperationException($"Keycloak posted no logout token for {person}");
    }

    private static string? SubjectOf(string token)
    {
        var payload = token.Split('.')[1].Replace('-', '+').Replace('_', '/');
        var json = Convert.FromBase64String(payload.PadRight(payload.Length + ((4 - (payload.Length % 4)) % 4), '='));
        using var claims = JsonDocument.Parse(json);
        return claims.RootElement.TryGetProperty("sub", out var sub) ? sub.GetString() : null;
    }

    /// <summary>A person of their own in the realm, member of <paramref name="group"/>: a test changes them without touching the others'.</summary>
    private async Task<(string Name, string Id)> NewPersonAsync(string group)
    {
        var name = "rita-" + Guid.NewGuid().ToString("N")[..8];
        using var admin = await AdminAsync();
        using var created = await admin.PostAsJsonAsync(new Uri("admin/realms/foundry/users", UriKind.Relative), new JsonObject
        {
            ["username"] = name,
            ["enabled"] = true,
            ["firstName"] = "Rita",
            ["lastName"] = "Renewal",
            ["email"] = name + "@example.org",
            ["emailVerified"] = true,
            ["groups"] = new JsonArray(JsonValue.Create("/" + group)),
            ["credentials"] = new JsonArray(new JsonObject { ["type"] = "password", ["value"] = name + "-password", ["temporary"] = false }),
        }, TestContext.Current.CancellationToken);
        created.EnsureSuccessStatusCode();
        return (name, created.Headers.Location!.Segments[^1]);
    }

    /// <summary>The admin API of the shared Keycloak, signed in as its administrator.</summary>
    private async Task<HttpClient> AdminAsync()
    {
        var admin = new HttpClient { BaseAddress = new Uri(infrastructure.Keycloak.GetBaseAddress()) };
        using var login = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "password",
            ["client_id"] = "admin-cli",
            ["username"] = "admin",
            ["password"] = "admin",
        });
        using var token = await admin.PostAsync(new Uri("realms/master/protocol/openid-connect/token", UriKind.Relative), login, TestContext.Current.CancellationToken);
        token.EnsureSuccessStatusCode();
        var bearer = (await token.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken)).GetProperty("access_token").GetString();
        admin.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
        return admin;
    }

    /// <summary>The public key as a JWK set, under the identifier Foundry signs its assertions with.</summary>
    private static string Jwks()
    {
        var parameters = Key.ExportParameters(includePrivateParameters: false);
        return new JsonObject
        {
            ["keys"] = new JsonArray(new JsonObject
            {
                ["kty"] = "RSA",
                ["use"] = "sig",
                ["alg"] = "RS256",
                ["kid"] = ClientKey.Of(Key).Id,
                ["n"] = Base64Url(parameters.Modulus!),
                ["e"] = Base64Url(parameters.Exponent!),
            }),
        }.ToJsonString();
    }

    private static string Base64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    [GeneratedRegex("<form[^>]*action=\"([^\"]+)\"", RegexOptions.IgnoreCase)]
    private static partial Regex PostedForm();

    [GeneratedRegex("<input type=\"hidden\" name=\"([^\"]+)\" value=\"([^\"]*)\"", RegexOptions.IgnoreCase)]
    private static partial Regex HiddenField();

    [GeneratedRegex("<form[^>]*id=\"kc-form-login\"[^>]*action=\"([^\"]+)\"", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex FormAction();

    /// <summary>The host with the web page's client on: the realm, the client and the file of its key.</summary>
    private sealed class BrowserSessionHost(string realm, string keyFile, string cookieKeyFile, string decisions, HttpMessageHandler? providerChannel)
        : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseSetting("foundry:otlp:http:port", "0");
            builder.UseSetting("foundry:otlp:grpc:port", "0");
            builder.UseSetting("foundry:traffic:tokens-path", Path.Combine(AppContext.BaseDirectory, "Simulations", "traffic", "tokens.properties"));
            builder.UseSetting("foundry:team-spaces:directory", Path.Combine(AppContext.BaseDirectory, "Simulations", "team-spaces"));
            builder.UseSetting("FOUNDRY_OIDC_AUTH_SERVER_URL", realm);
            builder.UseSetting("FOUNDRY_BFF_CLIENT_ID", Client);
            builder.UseSetting("FOUNDRY_BFF_CLIENT_KEY_FILE", keyFile);
            builder.UseSetting("foundry:decisions:directory", decisions);
            builder.UseSetting("FOUNDRY_BFF_COOKIE_KEY_FILE", cookieKeyFile);
            builder.UseSetting("FOUNDRY_HOST_ORIGINS", MicrocksOrigin);
            if (providerChannel is not null)
            {
                builder.ConfigureTestServices(services => services.Configure<OpenIdConnectOptions>(
                    BrowserSession.SignInScheme, options => options.BackchannelHttpHandler = providerChannel));
            }
        }
    }

    /// <summary>
    /// The way from Foundry to the provider when the provider has another name inside: every call goes to
    /// <paramref name="provider"/>'s host and port, which then announces itself under that address, not the one Foundry asked.
    /// </summary>
    private sealed class ToAddress(Uri provider) : DelegatingHandler(new HttpClientHandler())
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            request.RequestUri = new UriBuilder(request.RequestUri!) { Scheme = provider.Scheme, Host = provider.Host, Port = provider.Port }.Uri;
            return base.SendAsync(request, cancellationToken);
        }
    }
}
