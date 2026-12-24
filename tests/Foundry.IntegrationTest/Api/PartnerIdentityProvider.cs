using System.Net;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Foundry.Api.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// An OpenID Connect provider a test holds whole, on a port of its own: what Keycloak never does can be asked of it (a token
/// signed for another issuer, no refresh token, no lifetime, a claim it makes up). It signs in the person of
/// <see cref="Person"/> without a password.
/// </summary>
internal sealed class PartnerIdentityProvider : IAsyncDisposable
{
    private readonly RSA rsa = RSA.Create(2048);
    private readonly WebApplication server;
    private int exchanges;

    private PartnerIdentityProvider()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        server = builder.Build();
        server.MapGet("/.well-known/openid-configuration", () => Down ? Results.StatusCode(503) : Json(new JsonObject
        {
            ["issuer"] = Issuer,
            ["authorization_endpoint"] = Issuer + "/authorize",
            ["token_endpoint"] = Issuer + "/token",
            ["jwks_uri"] = Issuer + "/jwks",
        }));
        server.MapGet("/jwks", () => Json(new JsonObject { ["keys"] = new JsonArray(PublicKey()) }));
        server.MapPost("/token", (Delegate)ExchangeAsync);
    }

    public string Issuer => server.Urls.First();

    /// <summary>The claims of the person every token is of.</summary>
    public Dictionary<string, object> Person { get; set; } = [];

    /// <summary>The clock the tokens are dated by.</summary>
    public TimeProvider Clock { get; set; } = TimeProvider.System;

    /// <summary>Whether a sign-in gives a refresh token.</summary>
    public bool Refreshes { get; init; } = true;

    /// <summary>The lifetime a token answer announces, none when null.</summary>
    public int? ExpiresIn { get; init; } = 3600;

    /// <summary>Whether the provider does not say who it is any more: its discovery document answers 503.</summary>
    public bool Down { get; set; }

    /// <summary>The status every question for tokens is answered with, none when the provider answers them.</summary>
    public HttpStatusCode? Refusing { get; set; }

    /// <summary>Whether the provider answers a question for tokens with a page, as a proxy in maintenance does.</summary>
    public bool AnswersAPage { get; set; }

    /// <summary>How many times tokens were asked: a sign-in, then each renewal.</summary>
    public int Exchanges => exchanges;

    /// <summary>The provider, started.</summary>
    public static async Task<PartnerIdentityProvider> StartAsync(Dictionary<string, object> person, bool refreshes = true, int? expiresIn = 3600)
    {
        var provider = new PartnerIdentityProvider { Person = person, Refreshes = refreshes, ExpiresIn = expiresIn };
        await provider.server.StartAsync(TestContext.Current.CancellationToken);
        return provider;
    }

    /// <summary>A bearer token for the API, signed by this provider, whoever <paramref name="issuer"/> says it is.</summary>
    public string Bearer(string? issuer = null) => Token("microcks-foundry", issuer ?? Issuer, null);

    /// <summary>
    /// Signs the person in from <paramref name="login"/>: the address Foundry comes back to. The answer goes to
    /// <paramref name="callback"/> when given, in place of the address Foundry asked it at.
    /// </summary>
    public static async Task<HttpResponseMessage> SignInAsync(HttpClient browser, string login, string? callback = null)
    {
        var cancellation = TestContext.Current.CancellationToken;
        using var started = await browser.GetAsync(login, cancellation);
        Assert.Equal(HttpStatusCode.Redirect, started.StatusCode);
        var asked = QueryHelpers.ParseQuery(started.Headers.Location!.Query);
        // The code is the nonce, which the ID token carries back.
        using var answer = new FormUrlEncodedContent(new Dictionary<string, string> { ["code"] = asked["nonce"]!, ["state"] = asked["state"]! });
        return await browser.PostAsync(callback ?? new Uri(asked["redirect_uri"]!).AbsolutePath, answer, cancellation);
    }

    public async ValueTask DisposeAsync()
    {
        await server.DisposeAsync();
        rsa.Dispose();
    }

    private static IResult Json(JsonObject document) => Results.Text(document.ToJsonString(), "application/json");

    private async Task<IResult> ExchangeAsync(HttpContext context)
    {
        Interlocked.Increment(ref exchanges);
        if (Refusing is { } status)
        {
            return Results.StatusCode((int)status);
        }

        if (AnswersAPage)
        {
            return Results.Text("<html>Maintenance</html>", "text/html");
        }

        var form = await context.Request.ReadFormAsync(context.RequestAborted);
        var nonce = form["grant_type"] == "authorization_code" ? form["code"].ToString() : null;
        var answer = new JsonObject
        {
            ["access_token"] = Bearer(),
            ["token_type"] = "Bearer",
            ["id_token"] = Token(form["client_id"].ToString(), Issuer, nonce),
        };
        if (Refreshes)
        {
            answer["refresh_token"] = "refresh";
        }

        if (ExpiresIn is { } seconds)
        {
            answer["expires_in"] = seconds;
        }

        return Json(answer);
    }

    private string Token(string audience, string issuer, string? nonce)
    {
        var claims = new Dictionary<string, object>(Person);
        if (nonce is not null)
        {
            claims["nonce"] = nonce;
        }

        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            IssuedAt = Clock.GetUtcNow().UtcDateTime,
            Expires = Clock.GetUtcNow().UtcDateTime.AddHours(1),
            Claims = claims,
            SigningCredentials = new SigningCredentials(new RsaSecurityKey(rsa) { KeyId = KeyId }, SecurityAlgorithms.RsaSha256),
        });
    }

    private string KeyId => ClientKey.Of(rsa).Id;

    private JsonObject PublicKey()
    {
        var parameters = rsa.ExportParameters(includePrivateParameters: false);
        return new JsonObject
        {
            ["kty"] = "RSA",
            ["use"] = "sig",
            ["alg"] = "RS256",
            ["kid"] = KeyId,
            ["n"] = Base64UrlEncoder.Encode(parameters.Modulus!),
            ["e"] = Base64UrlEncoder.Encode(parameters.Exponent!),
        };
    }
}
