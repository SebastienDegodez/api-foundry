using System.Collections.Concurrent;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Foundry.IntegrationTest.Forges;

/// <summary>
/// An Azure DevOps a test holds whole, on a port of its own, for what Microcks cannot play (<see cref="AzureDevOpsSimulation"/> is Microcks): the bytes of a
/// file that is no UTF-8, the pull requests a run opens then finds beside the branches it pushes to a real git, the token signed while the run lasts. It serves
/// the REST API of the organisation contoso under <c>/contoso</c>, as <c>https://dev.azure.com</c> does; the issuers of its tokens are Microcks'
/// (<see cref="PipelinesIssuerSimulation"/>). What it answers follows the documentation of Microsoft; the claims of a token are not documented.
/// </summary>
internal sealed class AzureDevOpsServer : IAsyncDisposable
{
    public const string SdkRepository = "contoso/payments/acme-payments-sdk-dotnet";
    public const string SdkId = "b1a7c1de-52c0-4a5f-8a53-6d1c2f0e7a11";
    public const string ContractRepository = "contoso/payments/acme-payments-contract";
    public const string ContractPath = "openapi/acme-payments.yaml";
    public const string OtherRepository = "contoso/checkout/order-web";
    public const string OtherId = "c2b8d2ef-63d1-4b60-9b64-7e2d3a1f8b22";
    public const string BuildToken = "build-identity-token";

    private const string Repositories = "/{organisation}/{project}/_apis/git/repositories/{repository}";

    /// <summary>The two branches of a pull request: only one is active from one to the other.</summary>
    private static readonly string[] Ends = ["sourceRefName", "targetRefName"];

    private readonly WebApplication server;

    private AzureDevOpsServer(string issuers)
    {
        Issuers = issuers;
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        server = builder.Build();
        server.Use((context, next) => AnswerAsync(context, next));
        server.MapGet(Repositories, (string repository) => Named(repository) is { } name ? Json(Described(name)) : Results.StatusCode(404));
        server.MapGet(Repositories + "/commits", (HttpRequest request, string repository) => Named(repository) is { } name && Commits.TryGetValue(
                (name, Asked(request, "searchCriteria.itemPath").TrimStart('/'), Asked(request, "searchCriteria.itemVersion.versionType"), Asked(request, "searchCriteria.itemVersion.version")), out var commits)
            ? Listed(commits.Select(commit => new JsonObject { ["commitId"] = commit }))
            : Results.StatusCode(404));
        server.MapGet(Repositories + "/items", (HttpRequest request, string repository) =>
            Named(repository) is { } name && Files.TryGetValue(
                (name, Asked(request, "versionDescriptor.versionType") == "commit" ? Asked(request, "versionDescriptor.version") : string.Empty, Asked(request, "path").TrimStart('/')), out var file)
                ? Asked(request, "$format") == "octetStream" ? Results.Bytes(file, "application/octet-stream") : Json(new JsonObject { ["content"] = System.Text.Encoding.UTF8.GetString(file) })
                : Results.StatusCode(404));
        // The organisation of each name, by its identifier: a preview of the API, which its version must say.
        server.MapGet("/{organisation}/_apis/connectionData", (HttpRequest request) => Asked(request, "api-version").Contains("-preview", StringComparison.Ordinal)
            ? Json(new JsonObject { ["instanceId"] = Organisation })
            : Results.StatusCode(400));
        server.MapGet("/{organisation}/{project}/_apis/build/definitions", (HttpRequest request) => Listed(Pipelines
            .Where(pipeline => Asked(request, "repositoryId") == pipeline["repository"]!.GetValue<string>() && Asked(request, "yamlFilename") == pipeline["path"]!.GetValue<string>())
            .Select(pipeline => pipeline.DeepClone())));
        server.MapPost("/{organisation}/{project}/_apis/pipelines", async (HttpRequest request) =>
        {
            var asked = await BodyOf(request);
            var pipeline = new JsonObject
            {
                ["id"] = Pipelines.Count + 1,
                ["name"] = asked["name"]!.GetValue<string>(),
                ["path"] = asked["configuration"]!["path"]!.GetValue<string>(),
                ["repository"] = asked["configuration"]!["repository"]!["id"]!.GetValue<string>(),
            };
            Pipelines.Enqueue(pipeline);
            return Json((JsonObject)pipeline.DeepClone());
        });
        server.MapPost("/{organisation}/{project}/_apis/pipelines/{id:int}/runs", async (HttpRequest request, int id) =>
        {
            Runs.Enqueue((Pipelines.Single(pipeline => pipeline["id"]!.GetValue<int>() == id)["path"]!.GetValue<string>(), await BodyOf(request)));
            return Json(new JsonObject { ["id"] = 100 + Runs.Count });
        });
        server.MapGet(Repositories + "/pullrequests", (HttpRequest request) => Listed(PullRequests.Reverse()
            .Where(pull => pull["status"]!.GetValue<string>() == Asked(request, "searchCriteria.status")
                && pull["sourceRefName"]!.GetValue<string>() == Asked(request, "searchCriteria.sourceRefName")
                && (Asked(request, "searchCriteria.targetRefName") is var target && (target.Length == 0 || pull["targetRefName"]!.GetValue<string>() == target)))
            .Select(pull => Shortened((JsonObject)pull.DeepClone()))));
        server.MapGet(Repositories + "/pullrequests/{number:int}", (int number) => Json((JsonObject)Pull(number).DeepClone()));
        server.MapPost(Repositories + "/pullrequests", async (HttpRequest request) =>
        {
            var asked = await BodyOf(request);
            if (PullRequests.Any(pull => pull["status"]!.GetValue<string>() == "active"
                && Ends.All(end => pull[end]!.GetValue<string>() == asked[end]!.GetValue<string>())))
            {
                return Json(new JsonObject { ["message"] = "TF401179: An active pull request for the source and target branch already exists." }, 409);
            }

            asked["pullRequestId"] = PullRequests.Count + 1;
            asked["status"] = "active";
            PullRequests.Enqueue(asked);
            return Json((JsonObject)asked.DeepClone(), 201);
        });
        server.MapPatch(Repositories + "/pullrequests/{number:int}", async (HttpRequest request, int number) =>
        {
            foreach (var (name, value) in await BodyOf(request))
            {
                Pull(number)[name] = value!.DeepClone();
            }

            return Json((JsonObject)Pull(number).DeepClone());
        });
        // What a job asks at SYSTEM_OIDCREQUESTURI.
        server.MapPost("/contoso/oidctoken", (HttpRequest request) => request.Headers.Authorization == "Bearer " + BuildToken && Asked(request, "api-version").Length > 0
            ? Json(new JsonObject { ["oidcToken"] = PipelinesIssuerSimulation.TokenOf(Issuer, SdkId, DateTimeOffset.UtcNow, Claims) })
            : Results.StatusCode(401));
    }

    /// <summary>The address the issuers of the tokens of its pipelines begin with.</summary>
    public string Issuers { get; }

    /// <summary>The identifier of its organisation contoso.</summary>
    public string Organisation { get; set; } = PipelinesIssuerSimulation.Contoso;

    /// <summary>The issuer of the tokens of its organisation.</summary>
    public string Issuer => Issuers + "/" + Organisation;

    public string Address => server.Urls.First();

    /// <summary>The address of its organisation contoso, as a job reads it (<c>SYSTEM_COLLECTIONURI</c>).</summary>
    public string Collection => Address + "/contoso/";

    /// <summary>The identifier of each repository it holds, by the name a person gives it.</summary>
    public ConcurrentDictionary<string, string> Ids { get; } = new(StringComparer.OrdinalIgnoreCase)
    {
        [SdkRepository] = SdkId,
        [ContractRepository] = "a0f6b0cd-41bf-494e-9942-5c0b1efd6900",
        [OtherRepository] = OtherId,
    };

    /// <summary>The bytes of each file it holds, by repository, commit (empty for the default branch) and path.</summary>
    public ConcurrentDictionary<(string Repository, string Commit, string Path), byte[]> Files { get; } = new();

    /// <summary>The commits that changed a file, the most recent first, by repository, path, then kind and name of the version asked, empty for the default branch.</summary>
    public ConcurrentDictionary<(string Repository, string Path, string Kind, string Version), IReadOnlyList<string>> Commits { get; } = new();

    /// <summary>The pipelines created, in order: name, file, repository.</summary>
    public ConcurrentQueue<JsonObject> Pipelines { get; } = new();

    /// <summary>The runs asked, in order: the file of the pipeline and the body received.</summary>
    public ConcurrentQueue<(string Pipeline, JsonObject Body)> Runs { get; } = new();

    /// <summary>The pull requests opened, in order.</summary>
    public ConcurrentQueue<JsonObject> PullRequests { get; } = new();

    /// <summary>The claims of the token of a run that are not those of the default branch.</summary>
    public Dictionary<string, object?> Claims { get; } = [];

    /// <summary>What every call of this method and this last segment of path answers, « POST pullrequests ».</summary>
    public ConcurrentDictionary<string, int> Refused { get; } = new();

    /// <summary>The next call of this method and this last segment of path answers 500, once.</summary>
    public string? Interrupted { get; set; }

    /// <summary>What every call answers, when it is not what is asked.</summary>
    public int? Answers { get; set; }

    /// <summary>The calls received, in order: method and path.</summary>
    public ConcurrentQueue<string> Calls { get; } = new();

    /// <summary>One whose tokens are signed by an issuer of this address.</summary>
    public static async Task<AzureDevOpsServer> StartAsync(string issuers, CancellationToken cancellationToken)
    {
        var server = new AzureDevOpsServer(issuers);
        await server.server.StartAsync(cancellationToken);
        return server;
    }

    public ValueTask DisposeAsync() => server.DisposeAsync();

    /// <summary>The pipeline of the regeneration exists already, the first of the project: the one the tokens of <see cref="PipelinesIssuerSimulation"/> name.</summary>
    public void HoldTheRegeneration() => Pipelines.Enqueue(new JsonObject
    {
        ["id"] = 1,
        ["name"] = "acme-payments-sdk-dotnet-regenerate",
        ["path"] = "azure-pipelines-regenerate.yml",
        ["repository"] = SdkId,
    });

    /// <summary>The kind of a call: its method and the last segment of its path that is no number.</summary>
    private static string KindOf(HttpRequest request) =>
        request.Method + " " + request.Path.Value!.Split('/').Last(segment => !int.TryParse(segment, out _));

    private static string Asked(HttpRequest request, string name) => request.Query[name].ToString();

    private static async Task<JsonObject> BodyOf(HttpRequest request) => (await JsonNode.ParseAsync(request.Body))!.AsObject();

    private static IResult Json(JsonObject body, int status = 200) => Results.Text(body.ToJsonString(), "application/json", statusCode: status);

    private static IResult Listed(IEnumerable<JsonNode> values) => Json(new JsonObject { ["value"] = new JsonArray([.. values]) });

    /// <summary>A list cuts a description after 400 characters.</summary>
    private static JsonObject Shortened(JsonObject pull)
    {
        var description = pull["description"]?.GetValue<string>() ?? string.Empty;
        pull["description"] = description[..Math.Min(400, description.Length)];
        return pull;
    }

    private async Task AnswerAsync(HttpContext context, Func<Task> next)
    {
        Calls.Enqueue(context.Request.Method + " " + context.Request.Path);
        var kind = KindOf(context.Request);
        if (Interrupted == kind)
        {
            Interrupted = null;
            context.Response.StatusCode = 500;
        }
        else if ((Refused.TryGetValue(kind, out var status) ? status : Answers) is { } instead)
        {
            context.Response.StatusCode = instead;
        }
        else
        {
            await next();
        }
    }

    private JsonObject Pull(int number) => PullRequests.ElementAt(number - 1);

    /// <summary>The repository of this name or of this identifier; none.</summary>
    private string? Named(string repository) => Ids.FirstOrDefault(held => held.Value == repository || held.Key.EndsWith("/" + repository, StringComparison.OrdinalIgnoreCase)).Key;

    private JsonObject Described(string name) => new()
    {
        ["id"] = Ids[name],
        ["name"] = name.Split('/')[2],
        ["project"] = new JsonObject { ["id"] = "d3c9e3f0-74e2-4c71-8c75-8f3e4b2a9c33", ["name"] = name.Split('/')[1] },
        ["defaultBranch"] = "refs/heads/main",
        ["webUrl"] = Address + "/" + name.Replace("/payments/", "/payments/_git/", StringComparison.Ordinal),
    };
}
