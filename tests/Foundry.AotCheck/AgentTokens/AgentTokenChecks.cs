using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Foundry.AotCheck.AgentTokens;

/// <summary>
/// Agent tokens issued by OpenIddict (#694), run natively: an MCP client named by its metadata document connects with code
/// and PKCE through the person's session and Foundry's consent; its token is a JWS signed RSA for the MCP server's address,
/// with the scope, the space and the permissions, checked by JWKS like reShapr's gateway does; another audience, an expired
/// token, a replayed refresh token and a disconnected agent are refused; a refresh narrows to the person's current rights.
/// </summary>
internal static class AgentTokenChecks
{
    private const string McpResource = "https://mcp.foundry.example/mcp/api_foundry/catalogue";
    private const string AgentScope = "api_foundry.catalogue";
    private const string Payments = "payments";
    private const string GrantType = "grant_type";
    private const string ClientIdParameter = "client_id";
    private const string ResourceParameter = "resource";
    private const string RefreshTokenParameter = "refresh_token";
    // Loopback only, as a native client's redirect (RFC 8252): built, not written as a URI.
    private static readonly string RedirectUri = new UriBuilder(Uri.UriSchemeHttp, "localhost", 3118, "callback").Uri.AbsoluteUri;

    public static async Task Run()
    {
        await using var server = await AgentTokenServer.StartAsync(new AgentTokenSettings(McpResource, AgentScope, TimeSpan.FromMinutes(10), AllowLoopbackHttpMetadataDocuments: true));
        server.Rights.Grant("ines", Payments, "read", "generate");
        var clientId = server.Issuer + "clients/agent.json";
        using var browser = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, CookieContainer = new CookieContainer() }) { BaseAddress = new Uri(server.Issuer) };

        var metadata = await Discover(browser);
        var jwks = new JsonWebKeySet(await browser.GetStringAsync(new Uri(metadata.GetProperty("jwks_uri").GetString()!)));

        // The impostor's document names another client_id: no code, no redirect to its URIs.
        var impostor = await browser.GetAsync(AuthorizeUrl(server.Issuer + "clients/impostor.json", Pkce.Create().Challenge));
        Assert.That(impostor.StatusCode == HttpStatusCode.BadRequest, $"impostor's metadata document accepted: {impostor.StatusCode}");

        // Without a session the person signs in first (Foundry.Bff), then lands on Foundry's consent page.
        var pkce = Pkce.Create();
        var anonymous = await browser.GetAsync(AuthorizeUrl(clientId, pkce.Challenge));
        Assert.That(anonymous.Headers.Location?.AbsolutePath == "/bff/login", $"no sign-in asked: {anonymous.StatusCode} {anonymous.Headers.Location} {await anonymous.Content.ReadAsStringAsync()}");
        (await browser.GetAsync(new Uri("bff/test-sign-in?sub=ines", UriKind.Relative))).EnsureSuccessStatusCode();
        var toConsent = await browser.GetAsync(AuthorizeUrl(clientId, pkce.Challenge));
        Assert.That(toConsent.Headers.Location?.ToString().StartsWith("/consent?", StringComparison.Ordinal) == true, $"no consent page: {toConsent.Headers.Location}");
        var consentPage = await browser.GetStringAsync(toConsent.Headers.Location);
        Assert.That(consentPage == "payments: generate read", $"consent page offers {consentPage}");

        // More than the person's rights: refused, the client gets access_denied.
        var tooMuch = await Consent(browser, clientId, pkce.Challenge, "read propose", "P7D");
        Assert.That(tooMuch.Contains("error=access_denied", StringComparison.Ordinal), $"permissions beyond the person's rights granted: {tooMuch}");

        // A native client listens on a loopback port of its choosing (RFC 8252), its document names none: any port is accepted on
        // the hosts it names, another path is not.
        var authorize = AuthorizeUrl(clientId, pkce.Challenge).OriginalString;
        var otherPortUrl = authorize.Replace("localhost%3A3118", "127.0.0.1%3A40001", StringComparison.Ordinal);
        Assert.That(otherPortUrl != authorize, "the redirect URI was not changed");
        var otherPort = await browser.GetAsync(new Uri(otherPortUrl, UriKind.Relative));
        Assert.That(otherPort.Headers.Location?.ToString().StartsWith("/consent?", StringComparison.Ordinal) == true, $"loopback port refused: {otherPort.StatusCode}");
        var otherPath = await browser.GetAsync(new Uri(authorize.Replace("callback", "elsewhere", StringComparison.Ordinal), UriKind.Relative));
        Assert.That(otherPath.StatusCode == HttpStatusCode.BadRequest, $"unregistered redirect path accepted: {otherPath.StatusCode}");

        // The agent token.
        var code = Query(await Consent(browser, clientId, pkce.Challenge, "read generate", "P7D"), "code");
        var tokens = await Token(browser, new() { [GrantType] = "authorization_code", ["code"] = code, ["redirect_uri"] = RedirectUri, ["code_verifier"] = pkce.Verifier, [ClientIdParameter] = clientId, [ResourceParameter] = McpResource });
        var access = tokens.GetProperty("access_token").GetString()!;
        var refresh = tokens.GetProperty(RefreshTokenParameter).GetString()!;
        var token = await ValidateByJwks(access, server.Issuer, McpResource, jwks);
        Assert.That(access.Split('.').Length == 3, "access token encrypted, the gateway cannot read it");
        Assert.That(token.Alg == SecurityAlgorithms.RsaSha256 && token.Typ == "at+jwt" && jwks.Keys.Any(k => k.Kid == token.Kid && k.Kty == "RSA"), $"header {token.Alg} {token.Typ} {token.Kid}");
        Assert.That(token.GetClaim("sub").Value == "ines" && token.GetClaim(ClientIdParameter).Value == clientId, "subject or client");
        Assert.That(token.Audiences.SequenceEqual([McpResource]), $"audience {string.Join(',', token.Audiences)}");
        Assert.That(token.GetClaim("scope").Value == $"{AgentScope} offline_access", $"scope {token.GetClaim("scope").Value}");
        Assert.That(token.GetClaim(AgentTokenServer.SpaceClaim).Value == Payments, "space");
        Assert.That(token.GetClaim(AgentTokenServer.PermissionsClaim).Value == "read generate", "permissions");
        Assert.That(token.TryGetClaim("iat", out _) && token.ValidTo - token.IssuedAt <= TimeSpan.FromMinutes(10), $"lifetime {token.IssuedAt:o} {token.ValidTo:o}");
        Assert.That(!token.Claims.Any(c => c.Type.StartsWith("foundry_consent", StringComparison.Ordinal)), $"private claim in the access token: {string.Join(',', token.Claims.Select(c => c.Type))}");

        // Another service's audience: refused by the same JWKS.
        await Refused(access, server.Issuer, "https://foundry.example/api", jwks, typeof(SecurityTokenInvalidAudienceException));
        // OpenIddict's own validation, as a resource server of the MCP address, accepts it and refuses no token.
        Assert.That(await StandIn(browser, access) == "200 ines payments read generate", "OpenIddict validation refused the agent token");
        Assert.That(await StandIn(browser, null) == "401 ", "anonymous call accepted");

        // A refresh rotates and narrows to the person's current rights; replaying the old refresh token revokes the chain.
        server.Rights.Grant("ines", Payments, "read");
        var refreshed = await Token(browser, new() { [GrantType] = RefreshTokenParameter, [RefreshTokenParameter] = refresh, [ClientIdParameter] = clientId, [ResourceParameter] = McpResource });
        var narrowed = await ValidateByJwks(refreshed.GetProperty("access_token").GetString()!, server.Issuer, McpResource, jwks);
        Assert.That(narrowed.GetClaim(AgentTokenServer.PermissionsClaim).Value == "read", "permissions not narrowed at refresh");
        var rotated = refreshed.GetProperty(RefreshTokenParameter).GetString()!;
        Assert.That(rotated != refresh, "refresh token not rotated");
        await RefusedGrant(browser, clientId, refresh, "replayed refresh token accepted");
        await RefusedGrant(browser, clientId, rotated, "refresh token of a replayed chain accepted");

        // A short consent: the access token ends with it; disconnecting the agent revokes its refresh token.
        var shortPkce = Pkce.Create();
        _ = await browser.GetAsync(AuthorizeUrl(clientId, shortPkce.Challenge));
        var shortCode = Query(await Consent(browser, clientId, shortPkce.Challenge, "read", "PT2S"), "code");
        var shortTokens = await Token(browser, new() { [GrantType] = "authorization_code", ["code"] = shortCode, ["redirect_uri"] = RedirectUri, ["code_verifier"] = shortPkce.Verifier, [ClientIdParameter] = clientId, [ResourceParameter] = McpResource });
        var shortAccess = shortTokens.GetProperty("access_token").GetString()!;
        Assert.That((await ValidateByJwks(shortAccess, server.Issuer, McpResource, jwks)).ValidTo <= DateTime.UtcNow.AddSeconds(3), "access token outlives the consent");
        await Disconnect(server, "ines", clientId);
        await RefusedGrant(browser, clientId, shortTokens.GetProperty(RefreshTokenParameter).GetString()!, "refresh token of a disconnected agent accepted");
        await Task.Delay(TimeSpan.FromSeconds(3), CheckToken.Token);
        await Refused(shortAccess, server.Issuer, McpResource, jwks, typeof(SecurityTokenExpiredException));
        Assert.That((await StandIn(browser, shortAccess)).StartsWith("401", StringComparison.Ordinal), "OpenIddict validation accepted an expired token");
    }

    private static async Task<JsonElement> Discover(HttpClient browser)
    {
        var oauth = JsonDocument.Parse(await browser.GetStringAsync(new Uri(".well-known/oauth-authorization-server", UriKind.Relative))).RootElement;
        var oidc = JsonDocument.Parse(await browser.GetStringAsync(new Uri(".well-known/openid-configuration", UriKind.Relative))).RootElement;
        Assert.That(oauth.GetProperty("issuer").GetString() == oidc.GetProperty("issuer").GetString(), "two discovery documents disagree");
        Assert.That(oauth.GetProperty("client_id_metadata_document_supported").GetBoolean(), "client_id_metadata_document_supported not announced");
        Assert.That(string.Join(',', oauth.GetProperty("code_challenge_methods_supported").EnumerateArray()) == "S256", "PKCE methods other than S256");
        Assert.That(!oauth.TryGetProperty("registration_endpoint", out _), "a registration endpoint appeared: revisit the ADR");
        return oauth;
    }

    private static Uri AuthorizeUrl(string clientId, string challenge) => new(QueryHelpers.AddQueryString("connect/authorize", new Dictionary<string, string?>
    {
        [ClientIdParameter] = clientId,
        ["response_type"] = "code",
        ["redirect_uri"] = RedirectUri,
        ["scope"] = AgentScope,
        [ResourceParameter] = McpResource,
        ["code_challenge"] = challenge,
        ["code_challenge_method"] = "S256",
        ["state"] = "s-1",
    }), UriKind.Relative);

    /// <summary>What Foundry's consent page posts: the authorization request, with the space, the permissions and the duration.</summary>
    private static async Task<string> Consent(HttpClient browser, string clientId, string challenge, string permissions, string duration)
    {
        var request = QueryHelpers.ParseQuery(AuthorizeUrl(clientId, challenge).OriginalString.Split('?')[1])
            .ToDictionary(p => p.Key, p => p.Value.ToString());
        request["foundry_space"] = Payments;
        request["foundry_permissions"] = permissions;
        request["foundry_duration"] = duration;
        using var form = new FormUrlEncodedContent(request);
        var response = await browser.PostAsync(new Uri("connect/authorize", UriKind.Relative), form);
        var location = response.Headers.Location?.ToString() ?? "";
        Assert.That(location.StartsWith(RedirectUri, StringComparison.Ordinal), $"consent did not return to the client: {response.StatusCode} {location}");
        return location;
    }

    private static string Query(string location, string name)
    {
        var value = QueryHelpers.ParseQuery(new Uri(location).Query)[name].ToString();
        Assert.That(value.Length > 0, $"no {name} in {location}");
        return value;
    }

    private static async Task<JsonElement> Token(HttpClient browser, Dictionary<string, string> parameters)
    {
        using var form = new FormUrlEncodedContent(parameters);
        var response = await browser.PostAsync(new Uri("connect/token", UriKind.Relative), form);
        var body = await response.Content.ReadAsStringAsync();
        Assert.That(response.IsSuccessStatusCode, $"token request refused: {body}");
        return JsonDocument.Parse(body).RootElement.Clone();
    }

    private static async Task RefusedGrant(HttpClient browser, string clientId, string refreshToken, string message)
    {
        using var form = new FormUrlEncodedContent(new Dictionary<string, string> { [GrantType] = RefreshTokenParameter, [RefreshTokenParameter] = refreshToken, [ClientIdParameter] = clientId });
        var response = await browser.PostAsync(new Uri("connect/token", UriKind.Relative), form);
        var body = await response.Content.ReadAsStringAsync();
        Assert.That(response.StatusCode == HttpStatusCode.BadRequest && body.Contains("\"invalid_grant\"", StringComparison.Ordinal), $"{message}: {body}");
    }

    /// <summary>« Agents connectés »: the person disconnects the agent, its authorization and tokens are revoked.</summary>
    private static async Task Disconnect(AgentTokenServer server, string subject, string clientId)
    {
        using var scope = server.Services.CreateScope();
        var authorizations = scope.ServiceProvider.GetRequiredService<IOpenIddictAuthorizationManager>();
        var tokens = scope.ServiceProvider.GetRequiredService<IOpenIddictTokenManager>();
        await foreach (var authorization in authorizations.FindAsync(subject, clientId, Statuses.Valid, type: null, scopes: null, CheckToken.Token))
        {
            await authorizations.TryRevokeAsync(authorization, CheckToken.Token);
            await tokens.RevokeByAuthorizationIdAsync((await authorizations.GetIdAsync(authorization, CheckToken.Token))!, CheckToken.Token);
        }
    }

    /// <summary>What reShapr's gateway does: the keys from the JWKS, the issuer, the MCP address as audience, RS only, no skew.</summary>
    private static async Task<JsonWebToken> ValidateByJwks(string token, string issuer, string audience, JsonWebKeySet jwks)
    {
        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, Parameters(issuer, audience, jwks));
        Assert.That(result.IsValid, $"agent token refused by JWKS: {result.Exception?.Message}");
        return (JsonWebToken)result.SecurityToken;
    }

    private static async Task Refused(string token, string issuer, string audience, JsonWebKeySet jwks, Type expected)
    {
        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, Parameters(issuer, audience, jwks));
        Assert.That(!result.IsValid && expected.IsInstanceOfType(result.Exception), $"expected {expected.Name}, got {result.Exception?.GetType().Name ?? "a valid token"}");
    }

    private static TokenValidationParameters Parameters(string issuer, string audience, JsonWebKeySet jwks) => new()
    {
        ValidIssuer = issuer,
        ValidAudience = audience,
        IssuerSigningKeys = jwks.GetSigningKeys(),
        ValidTypes = ["at+jwt"],
        ValidAlgorithms = [SecurityAlgorithms.RsaSha256, SecurityAlgorithms.RsaSsaPssSha256],
        RequireExpirationTime = true,
        ClockSkew = TimeSpan.Zero,
    };

    private static async Task<string> StandIn(HttpClient browser, string? token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri("mcp-stand-in", UriKind.Relative));
        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        var response = await browser.SendAsync(request);
        return $"{(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}";
    }

    private sealed record Pkce(string Verifier, string Challenge)
    {
        public static Pkce Create()
        {
            var verifier = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(32));
            return new Pkce(verifier, Base64UrlEncoder.Encode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier))));
        }
    }
}
