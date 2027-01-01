using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Foundry.Application.Access;
using Foundry.Application.Catalogue;
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Application.Proposal;
using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Access;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The hosts of the personal tokens (A6.1): Karim, whose address was given the role Contributor of checkout and whose group is
/// paiements, creates his tokens signed in to the page; whoever holds one calls with it alone. Every log line is kept, whatever its
/// level, and every pull request asked of the forge is counted.
/// </summary>
internal sealed class PersonalTokenHost(IReadOnlyDictionary<string, string> storage, FakeTimeProvider clock) : FoundryHost
{
    public const string Route = "/api/my-tokens";
    public const string Karim = "karim@acme.example";

    /// <summary>The client API Foundry MCP obtains the token of a person with.</summary>
    public const string Gateway = "foundry-mcp";

    private const string Checkout = "checkout";

    private static readonly DateTimeOffset Decided = new(2027, 1, 2, 9, 0, 0, TimeSpan.Zero);

    /// <summary>Everything the instance logged.</summary>
    public ConcurrentQueue<string> Logged { get; } = new();

    public CountedForge Forge { get; } = new();

    /// <summary>What « apis/payments.yaml » holds in the repository paiements declares; no space declares a repository when it is none.</summary>
    public string? RepositoryContract { get; set; }

    /// <summary>When set, the forge of that repository does not answer.</summary>
    public bool ForgeSilent { get; set; }

    protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>(storage)
    {
        ["foundry.catalogue.projection-interval"] = "0",
        ["foundry.mcp.person-client"] = Gateway,
        ["foundry.github.team-bindings"] = RepositoryContract is null ? "" : "paiements=acme/apis",
    };

    /// <summary>The settings of an instance whose state is in this folder, in files or in SQLite.</summary>
    public static Dictionary<string, string> StorageIn(string folder, string mode)
    {
        var decisions = Path.Combine(folder, "decisions");
        if (mode == "file")
        {
            return new() { ["foundry.decisions.directory"] = decisions };
        }

        var database = Path.Combine(folder, "foundry.db");
        if (!File.Exists(database))
        {
            using var connection = new SqliteConnection($"Data Source={database};Pooling=False");
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "StateStorage", "schema", "sqlite", "schema.sql"));
            command.ExecuteNonQuery();
        }

        return new() { ["foundry.decisions.directory"] = decisions, ["foundry.storage.mode"] = "sqlite", ["foundry.storage.sqlite.path"] = database };
    }

    /// <summary>Gives the address of Karim, or this one, this role in checkout, or in this space, or withdraws it.</summary>
    public Task GiveAsync(SpaceRole? role, string space = Checkout, string email = Karim) => Services.GetRequiredService<IRoleJournalGateway>().RecordAsync(new TeamSpaceId(space), new RoleDecisionId(Guid.NewGuid()),
        new RoleDecision(new RoleChange(PersonEmail.Named(email)!, new RoleReplacement(null, role)), new RoleTrace("Nadia", Decided)), Stop);

    /// <summary>The catalogue its last pass wrote: cart-api of checkout, payments-api of paiements, and these others.</summary>
    public Task HoldCatalogueAsync(params string[] more) => Services.GetRequiredService<ICatalogueStoreGateway>().WriteAsync(
        InternalCatalogue.Of([Owned("cart-api", Checkout), Owned("payments-api", "paiements"), .. more.Select(api => Owned(api, "paiements"))], clock.GetUtcNow()), Stop);

    /// <summary>Makes payments-api private to paiements.</summary>
    public Task HidePaymentsAsync() => Services.GetRequiredService<IApiVisibilityJournalGateway>().RecordAsync(new ApiName("payments-api"), new VisibilityDecisionId(Guid.NewGuid()),
        new VisibilityDecision(new VisibilityChange(ApiVisibility.Internal, ApiVisibility.Private), new VisibilityTrace(new VisibilityDecider("Inès", new TeamSpaceId("paiements")), Decided)), Stop);

    /// <summary>What Karim asks signed in to the page, his groups as his provider last gave them.</summary>
    public async Task<(HttpStatusCode Status, JsonElement Body, string? Cache)> AsKarimAsync(HttpMethod method, string route, object? body = null, string groups = "paiements", params (string Name, string Value)[] headers)
    {
        using var request = Proposals.Request(method, route, groups, body);
        request.Headers.Add(TestIdentity.SubjectHeader, "karim");
        request.Headers.Add(TestIdentity.EmailHeader, Karim);
        request.Headers.Add(TestIdentity.IssuerHeader, "https://id.acme.example");
        request.Headers.Add(TestIdentity.IssuedAtHeader, clock.GetUtcNow().ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture));
        foreach (var (name, value) in headers)
        {
            request.Headers.Remove(name);
            request.Headers.Add(name, value);
        }

        return await SendAsync(request);
    }

    /// <summary>The catalogue, then the agent of Karim, a contributor of checkout, which they connect for this space.</summary>
    public async Task ConnectClaudeAsync(PersonAgent claude, string space = Checkout, bool mayPropose = true)
    {
        await GiveAsync(SpaceRole.Contributor);
        await HoldCatalogueAsync();
        await new AgentJournal(Services.GetRequiredService<IAgentLines>())
            .RecordAsync(new RoleDecisionId(Guid.NewGuid()), agents => agents.Present(claude, clock.GetUtcNow()), Stop);
        var (connected, _, _) = await AsKarimAsync(HttpMethod.Post, "/api/my-agents/connections", new { client = claude.Client.Id, space, mayPropose });
        Assert.Equal(HttpStatusCode.NoContent, connected);
    }

    /// <summary>What someone else signed in to the page asks, known by this name and by the address made of it.</summary>
    public Task<(HttpStatusCode Status, JsonElement Body, string? Cache)> AsAsync(string person, HttpMethod method, string route, string groups = "none") =>
        AsKarimAsync(method, route, null, groups, (TestIdentity.SubjectHeader, person), (TestIdentity.EmailHeader, $"{person}@acme.example"));

    /// <summary>The token Karim creates for 30 days.</summary>
    public async Task<string> CreateAsync(string permission, string name = "poste de Karim", string space = Checkout)
    {
        var (status, created, _) = await AsKarimAsync(HttpMethod.Post, Route, new { name, space, permission, days = 30 });
        Assert.Equal(HttpStatusCode.Created, status);
        return created.GetProperty("token").GetString()!;
    }

    /// <summary>A call with this token alone, as the command line sends it.</summary>
    public async Task<(HttpStatusCode Status, JsonElement Body, string? Cache)> WithAsync(string token, HttpMethod method, string route, object? body = null, params (string Name, string Value)[] headers)
    {
        using var request = new HttpRequestMessage(method, route) { Content = body is null ? null : JsonContent.Create(body) };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Add("Accept-Language", "fr");
        foreach (var (name, value) in headers)
        {
            request.Headers.Add(name, value);
        }

        return await SendAsync(request);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureLogging(logging => logging.AddFilter<Kept>(_ => true).AddProvider(new Kept(Logged)));
        builder.ConfigureTestServices(services =>
        {
            services.Replace(ServiceDescriptor.Singleton<TimeProvider>(clock));
            services.Replace(ServiceDescriptor.Singleton<IPullRequestForgeGateway>(Forge));
            services.Replace(ServiceDescriptor.Singleton<IApiContractTextsGateway>(new Texts()));
            if (RepositoryContract is not null)
            {
                var repository = new Repository(this);
                services.AddSingleton<IRepositoryContractsGateway>(repository);
                services.AddSingleton<IRepositoryContractFilesGateway>(repository);
                services.AddSingleton<ITeamRepositoriesGateway>(repository);
                services.AddSingleton<ITeamSpaceContracts>(repository);
            }
        });
    }

    /// <summary>An API whose contract Microcks no longer holds.</summary>
    public const string Lost = "lost-api";

    /// <summary>The contract Microcks holds of every other API, with a comment its team wrote for itself.</summary>
    private sealed class Texts : IApiContractTextsGateway
    {
        public ValueTask<ImportedContractText?> TextOfAsync(ApiIdentity api, CancellationToken cancellationToken) => ValueTask.FromResult(api.Name.Value == Lost ? null :
            new ImportedContractText("openapi.yaml", $"openapi: 3.0.3\ninfo: {{title: {api.Name.Value}, version: '{api.Version.Value}'}}\n# ask Nadia first\npaths: {{}}\n"));

        public ValueTask<CatalogueOperationDescription?> OperationsAsync(string content, CancellationToken cancellationToken) => ValueTask.FromResult<CatalogueOperationDescription?>(null);

        public ValueTask<CatalogueOperationDescription?> EventOperationsAsync(ApiIdentity api, CancellationToken cancellationToken) => ValueTask.FromResult<CatalogueOperationDescription?>(null);
    }

    /// <summary>The repository acme/apis of paiements, which holds one contract.</summary>
    private sealed class Repository(PersonalTokenHost host) : IRepositoryContractsGateway, IRepositoryContractFilesGateway, ITeamRepositoriesGateway, ITeamSpaceContracts
    {
        private static readonly RepositoryName Apis = new(Foundry.Domain.SharedKernel.Forge.GitHub, "acme/apis");

        public ValueTask<ContractDocument?> ContractAtAsync(ContractLocation location, CancellationToken cancellationToken) =>
            ValueTask.FromResult(location.Path.Value == "apis/payments.yaml" ? new ContractDocument("payments.yaml", host.RepositoryContract!) : null);

        public ValueTask<RepositoryFiles?> FilesOnAsync(RepositoryBranch branch, CancellationToken cancellationToken) =>
            ValueTask.FromResult(host.ForgeSilent ? throw new RepositoryUnavailableException(branch.Repository.Forge) : (RepositoryFiles?)new RepositoryFiles(["apis/payments.yaml"], false));

        public ValueTask<DeclaredContractFiles?> DeclaredFilesOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(teamSpaceId.Value == "paiements" ? new DeclaredContractFiles(Apis, new ContractFilePattern("apis/*.yaml")) : null);

        public ValueTask<AllowedRepositories> RepositoriesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(teamSpaceId.Value == "paiements" ? new AllowedRepositories([Apis]) : AllowedRepositories.None());
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private static CatalogueEntry Owned(string api, string space) =>
        new(new ServedApi(ApiIdentity.Of(api, "1.0.0"), ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId(space)]), new ImportDate(Decided)));

    private async Task<(HttpStatusCode Status, JsonElement Body, string? Cache)> SendAsync(HttpRequestMessage request)
    {
        using var client = CreateClient();
        using var response = await client.SendAsync(request, Stop);
        var text = await response.Content.ReadAsStringAsync(Stop);
        return (response.StatusCode, text.Length > 0 && text[0] is '{' or '[' ? JsonDocument.Parse(text).RootElement.Clone() : default, response.Headers.CacheControl?.ToString());
    }

    private sealed class Kept(ConcurrentQueue<string> lines) : ILoggerProvider, ILogger
    {
        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            lines.Enqueue(formatter(state, exception) + " " + exception);

        public void Dispose()
        {
        }
    }

    /// <summary>A forge that opens every pull request, and counts them.</summary>
    internal sealed class CountedForge : IPullRequestForgeGateway
    {
        public int Opened { get; private set; }

        public ValueTask<Uri?> AddressOfAsync(RepositoryName repository, BranchName head, CancellationToken cancellationToken) => ValueTask.FromResult<Uri?>(null);

        public ValueTask<OpenedPullRequest> OpenAsync(PullRequestDelivery delivery, CancellationToken cancellationToken)
        {
            Opened++;
            return ValueTask.FromResult(new OpenedPullRequest(new Uri("https://github.com/acme/checkout/pull/7"), delivery.Branch(), new PullRequestPin("7", new MergeCommit("abc123"))));
        }
    }
}
