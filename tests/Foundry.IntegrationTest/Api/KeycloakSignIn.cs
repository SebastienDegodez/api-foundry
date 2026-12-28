using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Foundry.Api.Security;
using Foundry.IntegrationTest.Containers;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The server-side sign-in of the web page, as a browser goes through it with a realm of the shared Keycloak: the address of
/// Foundry that starts it, the form of Keycloak, the answer Keycloak posts back to Foundry. The client is <c>foundry-bff</c>,
/// authenticated by the key a test registers in the realm.
/// </summary>
internal static partial class KeycloakSignIn
{
    /// <summary>The client of the web page, in every realm.</summary>
    public const string Client = "foundry-bff";

    private static readonly SemaphoreSlim Registration = new(1, 1);
    private static readonly ConcurrentDictionary<(string Realm, string Client), string> Registered = new();

    /// <summary>
    /// Signs <paramref name="user"/> in from <paramref name="login"/>, Keycloak answering at <paramref name="callback"/>: the page
    /// to come back to, and the session cookie as a browser sends it.
    /// </summary>
    public static async Task<(string Back, string Cookie)> AsAsync(HttpClient browser, string login, string user, string callback)
    {
        var cancellation = TestContext.Current.CancellationToken;
        using var started = await browser.GetAsync(login, cancellation);
        Assert.Equal(HttpStatusCode.Redirect, started.StatusCode);
        // Keycloak marks its cookies Secure, and the test reaches it over http: they are sent back by hand, as is.
        using var keycloak = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });
        var form = await FormAsync(keycloak, started.Headers.Location!, cancellation);
        var action = WebUtility.HtmlDecode(FormAction().Match(form).Groups[1].Value);
        using var credentials = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["username"] = user,
            ["password"] = user + "-password",
            ["credentialId"] = string.Empty,
        });
        using var signedIn = await keycloak.PostAsync(new Uri(action), credentials, cancellation);
        // Keycloak answers with a page that posts the code back to Foundry (form_post): the code never shows in an address.
        var answer = await signedIn.Content.ReadAsStringAsync(cancellation);
        var posted = new Uri(WebUtility.HtmlDecode(PostedForm().Match(answer).Groups[1].Value));
        Assert.Equal(callback, posted.AbsolutePath);
        using var fields = new FormUrlEncodedContent(HiddenField().Matches(answer)
            .ToDictionary(field => field.Groups[1].Value, field => WebUtility.HtmlDecode(field.Groups[2].Value)));
        using var back = await browser.PostAsync(posted.PathAndQuery, fields, cancellation);
        Assert.Equal(HttpStatusCode.Redirect, back.StatusCode);
        var cookie = string.Join("; ", back.Headers.TryGetValues("Set-Cookie", out var set) ? set.Select(one => one.Split(';')[0]) : []);
        return (back.Headers.Location!.OriginalString, cookie);
    }

    /// <summary>The page with the form of Keycloak, once the redirections it starts with are followed, every cookie it sets sent back from then on.</summary>
    private static async Task<string> FormAsync(HttpClient keycloak, Uri address, CancellationToken cancellation)
    {
        var cookies = new Dictionary<string, string>();
        while (true)
        {
            using var answer = await keycloak.GetAsync(address, cancellation);
            foreach (var cookie in answer.Headers.TryGetValues("Set-Cookie", out var set) ? set : [])
            {
                cookies[cookie.Split('=')[0]] = cookie.Split(';')[0];
            }

            keycloak.DefaultRequestHeaders.Remove("Cookie");
            keycloak.DefaultRequestHeaders.Add("Cookie", string.Join("; ", cookies.Values));
            if (answer.StatusCode != HttpStatusCode.Redirect)
            {
                return await answer.Content.ReadAsStringAsync(cancellation);
            }

            address = new Uri(address, answer.Headers.Location!);
        }
    }

    /// <summary>Gives the public half of <paramref name="key"/> to <paramref name="client"/> of <paramref name="realm"/>, once per key, through the admin API. A client holds
    /// one key: test classes that run at the same time in one realm each have a client.</summary>
    public static async Task RegisterAsync(SharedInfrastructure infrastructure, string realm, RSA key, string client = Client)
    {
        var cancellation = TestContext.Current.CancellationToken;
        var id = ClientKey.Of(key).Id;
        await Registration.WaitAsync(cancellation);
        try
        {
            if (Registered.GetValueOrDefault((realm, client)) == id)
            {
                return;
            }

            using var admin = await AdminAsync(infrastructure);
            var clients = await admin.GetFromJsonAsync<JsonArray>(new Uri($"admin/realms/{realm}/clients?clientId={client}", UriKind.Relative), cancellation);
            var registered = clients![0]!.AsObject();
            registered["attributes"]!["jwks.string"] = Jwks(key);
            using var update = await admin.PutAsJsonAsync(new Uri($"admin/realms/{realm}/clients/{registered["id"]}", UriKind.Relative), registered, cancellation);
            update.EnsureSuccessStatusCode();
            Registered[(realm, client)] = id;
        }
        finally
        {
            Registration.Release();
        }
    }

    /// <summary>The admin API of the shared Keycloak, signed in as its administrator.</summary>
    public static async Task<HttpClient> AdminAsync(SharedInfrastructure infrastructure)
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

    /// <summary>The access token <paramref name="realm"/> gives <paramref name="user"/> for the API, as the CLI holds one.</summary>
    public static async Task<string> BearerAsync(SharedInfrastructure infrastructure, string realm, string user)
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
        using var response = await keycloak.PostAsync(new Uri(RealmOf(infrastructure, realm) + "/protocol/openid-connect/token"), form, TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken)).GetProperty("access_token").GetString()!;
    }

    /// <summary>The issuer of <paramref name="realm"/>.</summary>
    public static string RealmOf(SharedInfrastructure infrastructure, string realm) =>
        new Uri(new Uri(infrastructure.Keycloak.GetBaseAddress()), "realms/" + realm).ToString();

    /// <summary>The public key as a JWK set, under the identifier Foundry signs its assertions with.</summary>
    private static string Jwks(RSA key)
    {
        var parameters = key.ExportParameters(includePrivateParameters: false);
        return new JsonObject
        {
            ["keys"] = new JsonArray(new JsonObject
            {
                ["kty"] = "RSA",
                ["use"] = "sig",
                ["alg"] = "RS256",
                ["kid"] = ClientKey.Of(key).Id,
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
}
