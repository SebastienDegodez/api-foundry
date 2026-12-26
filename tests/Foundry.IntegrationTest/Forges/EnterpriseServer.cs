using System.Collections.Concurrent;
using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Foundry.IntegrationTest.Forges;

/// <summary>
/// A GitHub Enterprise Server a test holds whole, on a port of its own: what no simulation of GitHub's description can be asked
/// is asked of it (the OIDC tokens of its workflows, signed by keys it changes or stops publishing; the bytes of a file at a
/// commit). It serves the REST API Foundry calls under <c>/api/v3</c> and the issuer of its workflows under
/// <c>/_services/token</c>, as a real one does.
/// </summary>
internal sealed class EnterpriseServer : IAsyncDisposable
{
    public const string SdkRepository = "payments-team/acme-payments-sdk-dotnet";
    public const string ContractRepository = "payments-team/acme-payments-api";
    public const string ContractPath = "openapi/acme-payments.yaml";

    private readonly WebApplication server;
    private readonly ConcurrentDictionary<string, byte[]> blobs = new();
    private RSA key = RSA.Create(2048);
    private int issuerReadings;

    private EnterpriseServer()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        server = builder.Build();
        server.MapGet("/api/v3/repos/{owner}/{name}/installation", (string owner, string name) => Down ? Unavailable
            : Renamed.TryGetValue(owner + "/" + name, out var place) ? Moved(place + "/installation")
            : Ids.ContainsKey(owner + "/" + name) ? Installed() : Results.StatusCode(404));
        server.MapGet("/api/v3/repositories/{id:long}/installation", (long id) => Ids.Values.Contains(id) ? Installed() : Results.StatusCode(404));
        server.MapPost("/api/v3/app/installations/{id}/access_tokens", async (HttpRequest request) =>
        {
            var asked = await TextOf(request);
            Tokens.Enqueue(asked);
            if (Renamed.Keys.Any(name => asked.Contains("[\"" + name.Split('/')[1] + "\"]", StringComparison.Ordinal)))
            {
                return Results.StatusCode(422);
            }

            return Json(new JsonObject { ["token"] = "installation-token" }, 201);
        });
        server.MapGet("/api/v3/repos/{owner}/{name}/commits", (string owner, string name, string path, string? sha) => Commits.TryGetValue((owner + "/" + name, path, sha), out var commits)
            ? Results.Text(new JsonArray([.. commits.Select(commit => new JsonObject { ["sha"] = commit })]).ToJsonString(), "application/json")
            : Results.StatusCode(409));
        server.MapGet("/api/v3/repos/{owner}/{name}/git/blobs/{sha}", (string sha) => blobs.TryGetValue(sha, out var blob)
            ? Json(new JsonObject { ["encoding"] = "base64", ["content"] = Convert.ToBase64String(blob, Base64FormattingOptions.InsertLineBreaks) })
            : Results.StatusCode(404));
        server.MapPost("/api/v3/repos/{owner}/{name}/dispatches", async (HttpRequest request, string owner, string name) =>
        {
            if (DispatchForbidden)
            {
                return Results.StatusCode(403);
            }

            Dispatches.Enqueue((owner + "/" + name, await TextOf(request)));
            return Results.StatusCode(204);
        });
        server.MapGet("/api/v3/repos/{owner}/{name}", (string owner, string name) => Renamed.TryGetValue(owner + "/" + name, out var place) ? Moved(place)
            : Ids.TryGetValue(owner + "/" + name, out var id) ? Repository(owner + "/" + name, id) : Results.StatusCode(404));
        server.MapGet("/api/v3/repositories/{id:long}", (long id) => Ids.FirstOrDefault(held => held.Value == id) is { Key: { } name } ? Repository(name, id) : Results.StatusCode(404));
        server.MapGet("/api/v3/repos/{owner}/{name}/contents/{**path}", (string owner, string name, string path, string? @ref) =>
            Files.TryGetValue((owner + "/" + name, @ref ?? string.Empty, path), out var file)
                ? file.Length > 1024 * 1024 ? Json(new JsonObject { ["type"] = "file", ["encoding"] = "none", ["content"] = string.Empty, ["sha"] = BlobOf(file) })
                : Json(new JsonObject { ["type"] = "file", ["encoding"] = "base64", ["content"] = Convert.ToBase64String(file, Base64FormattingOptions.InsertLineBreaks) })
                : Folder(owner + "/" + name, @ref ?? string.Empty, path));
        server.MapGet("/api/v3/repos/{owner}/{name}/pulls", () => Results.Text("[]", "application/json"));
        server.MapGet("/_services/token/.well-known/openid-configuration", () => Interlocked.Increment(ref issuerReadings) > 0 && IssuerDown ? Unavailable : Json(new JsonObject
        {
            ["issuer"] = Issuer,
            ["jwks_uri"] = Issuer + "/.well-known/jwks",
            ["id_token_signing_alg_values_supported"] = new JsonArray("RS256"),
        }));
        server.MapGet("/_services/token/.well-known/jwks", () => Json(new JsonObject { ["keys"] = new JsonArray(PublicKey()) }));
        // What a job with id-token: write asks at ACTIONS_ID_TOKEN_REQUEST_URL.
        server.MapGet("/ci/token", (HttpContext context, string audience) => context.Request.Headers.Authorization == "Bearer ci-request-token"
            ? Json(new JsonObject { ["value"] = WorkflowToken(audience) })
            : Results.StatusCode(401));
    }

    /// <summary>What GitHub answers of a repository: its identifiers, its name and its default branch.</summary>
    private IResult Repository(string name, long id) => Json(new JsonObject
    {
        ["id"] = id,
        ["full_name"] = name,
        ["owner"] = new JsonObject { ["id"] = Accounts.GetValueOrDefault(name.Split('/')[0], 4199) },
        ["default_branch"] = "main",
    });

    private static IResult Installed() => Json(new JsonObject
    {
        ["id"] = 1,
        ["permissions"] = new JsonObject { ["contents"] = "write", ["pull_requests"] = "write", ["workflows"] = "write" },
    });

    /// <summary>What GitHub answers at the name a repository had.</summary>
    private static IResult Moved(string place) => Results.Redirect(place, permanent: true);

    private static IResult Unavailable => Results.StatusCode((int)HttpStatusCode.ServiceUnavailable);

    public string Address => server.Urls.First();

    /// <summary>The address of its REST API, which Foundry is set to (<c>foundry.github.url</c>).</summary>
    public string Api => Address + "/api/v3";

    /// <summary>The issuer of the tokens of its workflows.</summary>
    public string Issuer => Address + "/_services/token";

    /// <summary>The identifier of each repository it holds.</summary>
    public ConcurrentDictionary<string, long> Ids { get; } = new() { [SdkRepository] = 812734, [ContractRepository] = 812735 };

    /// <summary>Where each name a repository had leads to, without the end of the route asked (301).</summary>
    public ConcurrentDictionary<string, string> Renamed { get; } = new();

    /// <summary>The identifier of the account that holds the repositories of each owner.</summary>
    public ConcurrentDictionary<string, long> Accounts { get; } = new() { ["payments-team"] = 4101, ["checkout-team"] = 4102 };

    /// <summary>The bytes of each file it holds, by repository, commit (empty for the default branch) and path.</summary>
    public ConcurrentDictionary<(string Repository, string Commit, string Path), byte[]> Files { get; } = new();

    /// <summary>The commits that changed a file, the most recent first, by repository, path and the branch asked, none for the default one.</summary>
    public ConcurrentDictionary<(string Repository, string Path, string? Branch), IReadOnlyList<string>> Commits { get; } = new();

    /// <summary>The events sent to a repository, in order: the repository and the body received.</summary>
    public ConcurrentQueue<(string Repository, string Body)> Dispatches { get; } = new();

    /// <summary>The bodies of the tokens of the App asked, in order: the repositories and the rights each is limited to.</summary>
    public ConcurrentQueue<string> Tokens { get; } = new();

    /// <summary>Whether it forbids the App to send events.</summary>
    public bool DispatchForbidden { get; set; }

    /// <summary>Whether its REST API answers nothing any more.</summary>
    public bool Down { get; set; }

    /// <summary>Whether it publishes the keys of its workflows no more.</summary>
    public bool IssuerDown { get; set; }

    /// <summary>How many times the description of its issuer was read, answered or not.</summary>
    public int IssuerReadings => issuerReadings;

    /// <summary>A repository of this name deleted, then created again: another one, which another identifier names.</summary>
    public void CreateAgain(string repository, int id = 990001) => Ids[repository] = id;

    /// <summary>A repository renamed: its former name leads to its identifier, as GitHub does.</summary>
    public void Rename(string repository, string name)
    {
        Ids.TryRemove(repository, out var id);
        Ids[name] = id;
        Renamed[repository] = Api + "/repositories/" + id.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    public static async Task<EnterpriseServer> StartAsync(CancellationToken cancellationToken)
    {
        var server = new EnterpriseServer();
        await server.server.StartAsync(cancellationToken);
        return server;
    }

    /// <summary>Signs with another key from now on, the only one published.</summary>
    public void RotateKey()
    {
        key.Dispose();
        key = RSA.Create(2048);
    }

    /// <summary>
    /// The token of a run of the SDK repository on its default branch, for this audience, each claim replaced by the ones
    /// given (removed when null), signed by <paramref name="credentials"/> when given.
    /// </summary>
    public string WorkflowToken(string audience, IReadOnlyDictionary<string, object?>? claims = null, SigningCredentials? credentials = null, DateTimeOffset? at = null)
    {
        var now = at ?? DateTimeOffset.UtcNow;
        var all = new Dictionary<string, object?>
        {
            ["iss"] = Issuer,
            ["aud"] = audience,
            ["iat"] = now.ToUnixTimeSeconds(),
            ["nbf"] = now.AddMinutes(-1).ToUnixTimeSeconds(),
            ["exp"] = now.AddMinutes(5).ToUnixTimeSeconds(),
            ["sub"] = "repo:payments-team/acme-payments-sdk-dotnet:ref:refs/heads/main",
            ["repository"] = SdkRepository,
            ["repository_id"] = "812734",
            ["ref"] = "refs/heads/main",
            ["ref_type"] = "branch",
            ["event_name"] = "repository_dispatch",
        };
        foreach (var (name, value) in claims ?? new Dictionary<string, object?>())
        {
            all[name] = value;
        }

        var payload = JsonSerializer.Serialize(all.Where(claim => claim.Value is not null).ToDictionary());
        return new JsonWebTokenHandler { SetDefaultTimesOnTokenCreation = false }.CreateToken(payload, credentials ?? Credentials(key, KeyId(key)));
    }

    /// <summary>A signature by a key this server never published, whatever identifier it claims.</summary>
    public SigningCredentials Forged(RSA other) => Credentials(other, KeyId(key));

    /// <summary>A signature by a key of an identifier this server never published.</summary>
    public static SigningCredentials Unknown(RSA other, string id) => Credentials(other, id);

    /// <summary>A signature by the shared secret made of its public key, the confusion of algorithms of RFC 8725.</summary>
    public SigningCredentials PublicKeyAsSecret() =>
        new(new SymmetricSecurityKey(key.ExportSubjectPublicKeyInfo()) { KeyId = KeyId(key) }, SecurityAlgorithms.HmacSha256);

    public async ValueTask DisposeAsync()
    {
        await server.DisposeAsync();
        key.Dispose();
    }

    private static SigningCredentials Credentials(RSA rsa, string id) => new(new RsaSecurityKey(rsa) { KeyId = id }, SecurityAlgorithms.RsaSha256);

    private static string KeyId(RSA rsa) => Base64UrlEncoder.Encode(SHA256.HashData(rsa.ExportSubjectPublicKeyInfo()));

    private static async Task<string> TextOf(HttpRequest request)
    {
        using var reader = new StreamReader(request.Body);
        return await reader.ReadToEndAsync();
    }

    /// <summary>The files of a folder at a commit, 404 when it holds none.</summary>
    private IResult Folder(string repository, string commit, string path)
    {
        var entries = Files.Where(file => file.Key.Repository == repository && file.Key.Commit == commit && Path.GetDirectoryName(file.Key.Path) == path)
            .Select(file => new JsonObject { ["type"] = "file", ["name"] = Path.GetFileName(file.Key.Path), ["sha"] = BlobOf(file.Value) }).ToArray();
        return entries.Length == 0 ? Results.StatusCode(404) : Results.Text(new JsonArray([.. entries]).ToJsonString(), "application/json");
    }

    /// <summary>The identifier of the blob of a file too large for the route of the contents, which then answers no text.</summary>
    private string BlobOf(byte[] file)
    {
        var id = Convert.ToHexStringLower(SHA256.HashData(file));
        blobs[id] = file;
        return id;
    }

    private static IResult Json(JsonObject body, int status = 200) => Results.Text(body.ToJsonString(), "application/json", statusCode: status);

    private JsonObject PublicKey()
    {
        var parameters = key.ExportParameters(includePrivateParameters: false);
        return new JsonObject
        {
            ["kty"] = "RSA",
            ["use"] = "sig",
            ["alg"] = "RS256",
            ["kid"] = KeyId(key),
            ["n"] = Base64UrlEncoder.Encode(parameters.Modulus!),
            ["e"] = Base64UrlEncoder.Encode(parameters.Exponent!),
        };
    }
}
