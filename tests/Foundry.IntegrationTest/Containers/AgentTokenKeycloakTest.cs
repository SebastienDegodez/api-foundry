using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// Spike #694 (ADR-002): Keycloak issues the agent tokens and a confidential client authenticates with
/// <c>private_key_jwt</c> (RFC 7523). The client <c>foundry-agent-proof</c> of realm <c>agents</c> holds no secret: the
/// test makes a key pair, gives Keycloak only its certificate, and signs a client assertion with the private key. The
/// token Keycloak answers is checked as API Foundry MCP checks it: signature from the realm's JWKS, issuer, the MCP
/// address as audience, RS256; it carries the scope <c>api_foundry.catalogue</c> and the claims <c>foundry_space</c> and
/// <c>foundry_permissions</c> written by the scope's protocol mappers.
/// </summary>
public sealed class AgentTokenKeycloakTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private const string Realm = "agents";
    private const string Client = "foundry-agent-proof";
    private const string Scope = "api_foundry.catalogue";
    private const string McpAddress = "https://foundry.example.test/mcp/api-foundry/catalogue";
    private const string AssertionType = "urn:ietf:params:oauth:client-assertion-type:jwt-bearer";

    private static readonly HttpClient Http = new();

    // One key for the whole class: Keycloak caches a client's public key, so a second certificate uploaded for the
    // same client may not be seen by the next assertion (failed in CI as "Signature on JWT token failed validation").
    private static readonly RSA ClientKey = RSA.Create(2048);

    [Fact]
    public async Task A_client_signing_its_assertion_with_its_private_key_gets_an_agent_token_for_the_MCP_address()
    {
        var cancellation = TestContext.Current.CancellationToken;
        await RegisterCertificateAsync(ClientKey, cancellation);

        using var response = await TokenAsync(Assertion(ClientKey, TokenEndpoint()), cancellation);

        Assert.True(response.StatusCode == HttpStatusCode.OK, await response.Content.ReadAsStringAsync(cancellation));
        var token = await AccessTokenAsync(response, cancellation);
        var checkedToken = await CheckedAsync(token);
        Assert.True(checkedToken.IsValid, checkedToken.Exception?.Message);
        var jwt = (JsonWebToken)checkedToken.SecurityToken;
        Assert.Equal("RS256", jwt.Alg);
        Assert.Equal([McpAddress], jwt.Audiences);
        Assert.Contains(Scope, jwt.GetClaim("scope").Value.Split(' '));
        Assert.Equal("claims-team", jwt.GetClaim("foundry_space").Value);
        Assert.Equal("read", jwt.GetClaim("foundry_permissions").Value);
        Assert.False(string.IsNullOrEmpty(jwt.Subject));
    }

    [Fact]
    public async Task An_assertion_signed_with_another_key_is_refused()
    {
        var cancellation = TestContext.Current.CancellationToken;
        using var impostor = RSA.Create(2048);
        await RegisterCertificateAsync(ClientKey, cancellation);

        using var response = await TokenAsync(Assertion(impostor, TokenEndpoint()), cancellation);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("invalid_client", await ErrorAsync(response, cancellation));
    }

    [Fact]
    public async Task Without_an_assertion_the_client_is_refused()
    {
        var cancellation = TestContext.Current.CancellationToken;
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "password",
            ["client_id"] = Client,
            ["username"] = "karim",
            ["password"] = "karim-password",
            ["scope"] = Scope,
        });

        using var response = await Http.PostAsync(TokenEndpoint(), form, cancellation);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("invalid_client", await ErrorAsync(response, cancellation));
    }

    private Uri RealmAddress() => new(new Uri(infrastructure.Keycloak.GetBaseAddress()), $"realms/{Realm}/");

    private Uri TokenEndpoint() => new(RealmAddress(), "protocol/openid-connect/token");

    private static string Assertion(RSA key, Uri audience)
    {
        // Keycloak's clock may run slightly behind the runner's: an assertion "not yet valid" is refused as invalid_client.
        var now = DateTime.UtcNow.AddSeconds(-30);
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Client,
            Audience = audience.ToString(),
            IssuedAt = now,
            NotBefore = now,
            Expires = now.AddMinutes(2),
            Claims = new Dictionary<string, object>
            {
                ["sub"] = Client,
                ["jti"] = Guid.NewGuid().ToString(),
            },
            SigningCredentials = new SigningCredentials(new RsaSecurityKey(key), SecurityAlgorithms.RsaSha256),
        });
    }

    private async Task<HttpResponseMessage> TokenAsync(string assertion, CancellationToken cancellation)
    {
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "password",
            ["client_id"] = Client,
            ["client_assertion_type"] = AssertionType,
            ["client_assertion"] = assertion,
            ["username"] = "karim",
            ["password"] = "karim-password",
            ["scope"] = Scope,
        });
        return await Http.PostAsync(TokenEndpoint(), form, cancellation);
    }

    private static async Task<string> AccessTokenAsync(HttpResponseMessage response, CancellationToken cancellation)
    {
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellation));
        return body.RootElement.GetProperty("access_token").GetString()!;
    }

    private static async Task<string?> ErrorAsync(HttpResponseMessage response, CancellationToken cancellation)
    {
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellation));
        return body.RootElement.GetProperty("error").GetString();
    }

    private async Task<TokenValidationResult> CheckedAsync(string token)
    {
        var keys = new JsonWebKeySet(await Http.GetStringAsync(new Uri(RealmAddress(), "protocol/openid-connect/certs"),
            TestContext.Current.CancellationToken));
        return await new JsonWebTokenHandler().ValidateTokenAsync(token, new TokenValidationParameters
        {
            ValidIssuer = RealmAddress().ToString().TrimEnd('/'),
            ValidAudience = McpAddress,
            IssuerSigningKeys = keys.GetSigningKeys(),
            ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
            ClockSkew = TimeSpan.Zero,
        });
    }

    /// <summary>Gives Keycloak the public half only: a self-signed certificate of the key, as the client's credential.</summary>
    private async Task RegisterCertificateAsync(RSA key, CancellationToken cancellation)
    {
        var request = new CertificateRequest($"CN={Client}", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-1), DateTimeOffset.UtcNow.AddHours(1));
        using var admin = new HttpClient { BaseAddress = new Uri(infrastructure.Keycloak.GetBaseAddress()) };
        admin.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await AdminTokenAsync(admin, cancellation));
        using var clients = JsonDocument.Parse(await admin.GetStringAsync($"admin/realms/{Realm}/clients?clientId={Client}", cancellation));
        var id = clients.RootElement[0].GetProperty("id").GetString();
        using var upload = new MultipartFormDataContent
        {
            { new StringContent("Certificate PEM"), "keystoreFormat" },
            { new StringContent(certificate.ExportCertificatePem()), "file", "client.pem" },
        };

        using var response = await admin.PostAsync(
            $"admin/realms/{Realm}/clients/{id}/certificates/jwt.credential/upload-certificate", upload, cancellation);

        response.EnsureSuccessStatusCode();
    }

    private static async Task<string> AdminTokenAsync(HttpClient admin, CancellationToken cancellation)
    {
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "password",
            ["client_id"] = "admin-cli",
            ["username"] = "admin",
            ["password"] = "admin",
        });
        using var response = await admin.PostAsync("realms/master/protocol/openid-connect/token", form, cancellation);
        response.EnsureSuccessStatusCode();
        return await AccessTokenAsync(response, cancellation);
    }
}
