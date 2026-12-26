using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The issuers of the pipelines of Azure DevOps a test holds whole, on a port of its own: one for each organisation of <see cref="Organisations"/>, 404 for any
/// other. What the real ones answer for an organisation that does not exist is not checked here.
/// </summary>
internal sealed class PipelineIssuers : IAsyncDisposable
{
    private readonly RSA key = RSA.Create(2048);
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
            return !Organisations.Contains(organisation) ? Results.NotFound()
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

    /// <summary>How many times an issuer was asked who it is.</summary>
    public int Asked => asked;

    public static async Task<PipelineIssuers> StartAsync(params string[] organisations)
    {
        var issuers = new PipelineIssuers();
        issuers.Organisations.UnionWith(organisations);
        await issuers.server.StartAsync(TestContext.Current.CancellationToken);
        return issuers;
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

    private JsonObject PublicKey()
    {
        var parameters = key.ExportParameters(false);
        return new() { ["kty"] = "RSA", ["use"] = "sig", ["kid"] = "1", ["n"] = Base64UrlEncoder.Encode(parameters.Modulus), ["e"] = Base64UrlEncoder.Encode(parameters.Exponent) };
    }
}
