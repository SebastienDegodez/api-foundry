using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The issuers of the pipelines of Azure DevOps a test holds whole, on a port of its own: one for each organisation of <see cref="Organisations"/>, 404 for any
/// other. What the real ones answer for an organisation that does not exist is not checked here.
/// </summary>
internal sealed class PipelineIssuers : IAsyncDisposable
{
    private RSA key = RSA.Create(2048);
    private readonly WebApplication server;
    private int asked;

    private PipelineIssuers()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        server = builder.Build();
        server.MapGet("/{organisation}/.well-known/openid-configuration", (string organisation) =>
        {
            Interlocked.Increment(ref asked);
            return Down ? Results.StatusCode(503)
                : !Organisations.Contains(organisation) ? Results.NotFound()
                : Moved ? Results.Redirect($"/{organisation}/moved")
                : Described(organisation);
        });
        server.MapGet("/{organisation}/moved", (string organisation) => Described(organisation));
        server.MapGet("/{organisation}/.well-known/jwks", () => Json(new JsonObject { ["keys"] = new JsonArray(PublicKey()) }));
    }

    public string Address => server.Urls.First();

    public HashSet<string> Organisations { get; } = [];

    /// <summary>Whether every issuer sends whoever asks to another of its addresses.</summary>
    public bool Moved { get; set; }

    /// <summary>Whether no issuer answers any more.</summary>
    public bool Down { get; set; }

    /// <summary>How many times an issuer was asked who it is.</summary>
    public int Asked => asked;

    public static async Task<PipelineIssuers> StartAsync(params string[] organisations)
    {
        var issuers = new PipelineIssuers();
        issuers.Organisations.UnionWith(organisations);
        await issuers.server.StartAsync(TestContext.Current.CancellationToken);
        return issuers;
    }

    /// <summary>
    /// The token of a run of a pipeline of this organisation, as the ones seen in public: its audience is the fixed one, whatever it is asked for. Each claim is
    /// replaced by the ones given (removed when null), and it is signed by <paramref name="credentials"/> when given.
    /// </summary>
    public string TokenOf(string organisation, string repository, DateTimeOffset at, IReadOnlyDictionary<string, object?>? claims = null, SigningCredentials? credentials = null)
    {
        var all = new Dictionary<string, object?>
        {
            ["iss"] = $"{Address}/{organisation}",
            ["aud"] = "api://AzureADTokenExchange",
            ["sub"] = "p://contoso/Payments/acme-payments-sdk-dotnet-regenerate",
            ["iat"] = at.ToUnixTimeSeconds(),
            ["nbf"] = at.ToUnixTimeSeconds(),
            ["exp"] = at.AddHours(1).ToUnixTimeSeconds(),
            ["org_id"] = organisation,
            ["def_id"] = "1",
            ["rpo_id"] = repository,
            ["rpo_ref"] = "refs/heads/main",
        };
        foreach (var (name, value) in claims ?? new Dictionary<string, object?>())
        {
            all[name] = value;
        }

        return new JsonWebTokenHandler { SetDefaultTimesOnTokenCreation = false }
            .CreateToken(JsonSerializer.Serialize(all.Where(claim => claim.Value is not null).ToDictionary()), credentials ?? Signed(key));
    }

    /// <summary>The signature of this key, under the identifier of the one published.</summary>
    public SigningCredentials Signed(RSA by) => new(new RsaSecurityKey(by) { KeyId = KeyId }, SecurityAlgorithms.RsaSha256);

    /// <summary>A signature by the shared secret made of the public key, the confusion of algorithms of RFC 8725.</summary>
    public SigningCredentials PublicKeyAsSecret() =>
        new(new SymmetricSecurityKey(key.ExportSubjectPublicKeyInfo()) { KeyId = KeyId }, SecurityAlgorithms.HmacSha256);

    /// <summary>Signs with another key from now on, the only one published.</summary>
    public void RotateKey()
    {
        key.Dispose();
        key = RSA.Create(2048);
    }

    public async ValueTask DisposeAsync()
    {
        await server.DisposeAsync();
        key.Dispose();
    }

    private static IResult Json(JsonObject body) => Results.Text(body.ToJsonString(), "application/json");

    private IResult Described(string organisation) => Json(new JsonObject
    {
        ["issuer"] = $"{Address}/{organisation}",
        ["jwks_uri"] = $"{Address}/{organisation}/.well-known/jwks",
    });

    private string KeyId => Base64UrlEncoder.Encode(SHA256.HashData(key.ExportSubjectPublicKeyInfo()));

    private JsonObject PublicKey()
    {
        var parameters = key.ExportParameters(false);
        return new() { ["kty"] = "RSA", ["use"] = "sig", ["kid"] = KeyId, ["n"] = Base64UrlEncoder.Encode(parameters.Modulus), ["e"] = Base64UrlEncoder.Encode(parameters.Exponent) };
    }
}
