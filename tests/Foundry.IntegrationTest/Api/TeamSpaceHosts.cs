using Foundry.Application.Access;
using Foundry.Domain.Access;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Foundry.Application.TeamSpace;
using Foundry.Application.Proposal;
using Foundry.Application.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The host of the team space routes (EP-014-S02) as it runs: the test team folders on disk, the test team bindings
/// (<c>foundry.*.team-bindings</c>), no forge configured, and the team memory and first-launch journals on disk beside
/// the decisions.
/// </summary>
public class TeamSpaceHost : FoundryHost
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        base.ConfigureWebHost(builder);
        builder.UseSetting("foundry:github:team-bindings",
            "payments-team=payments/order-api,payments-team=payments/order-api-read-only,payments-team=payments/unknown-api,"
            + "audit-team=payments/order-api,binding-team=payments/order-api,payments-qa-team=payments/order-api,"
            + "values-team=payments/order-api,claims-team=claims/claims-api");
        builder.UseSetting("foundry:azure-devops:team-bindings", "payments-team=contoso/Payments/*");
    }
}

/// <summary>
/// The same host with doubles in place of the forge and of the journals on disk: the first launches and their journal, the
/// files of a branch, the repositories a team folder allows, the pull requests opened, the skill files and the memory
/// journal, each kept in memory, so that the route, the use case and the real team folder are proven together.
/// </summary>
public sealed class TeamSpaceDoublesHost : TeamSpaceHost
{
    public InMemorySetups Setups { get; } = new();

    public InMemoryMemoryJournal Memory { get; } = new();

    /// <summary>The pull requests asked of the forge.</summary>
    public List<PullRequestDelivery> PullRequests { get; } = [];

    /// <summary>What happens, once, while a change is checked; nothing unless a test says so.</summary>
    public Func<Task>? WhileChecking { get; set; }

    /// <summary>The forge as it is asked to close what was opened.</summary>
    internal ClosingForge Closings { get; } = new();

    private Task HappenAsync()
    {
        var happening = WhileChecking;
        WhileChecking = null;
        return happening?.Invoke() ?? Task.CompletedTask;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<ITeamSetupsGateway>(Setups);
            services.AddSingleton<ISetupJournalGateway>(Setups);
            services.AddSingleton<IMemoryJournalGateway>(Memory);
            services.AddSingleton<IRepositoryContractFilesGateway, BranchFiles>();
            services.AddSingleton<ITeamRepositoriesGateway>(new NamedRepositories(HappenAsync));
            services.AddSingleton<IPullRequestForgeGateway>(new OpeningForge(PullRequests));
            services.AddSingleton<IPullRequestMergesGateway>(Closings);
            services.AddSingleton<ITeamSkillFilesGateway, TeamSkillFiles>();
        });
    }

    /// <summary>The first launches recorded, and who ran each.</summary>
    public sealed class InMemorySetups : ITeamSetupsGateway, ISetupJournalGateway
    {
        private readonly Dictionary<TeamSpaceId, TeamSetup> setups = [];

        public List<string> Journal { get; } = [];

        public SetupState State(TeamSpaceId teamSpaceId) => setups.ContainsKey(teamSpaceId) ? SetupState.SetUp : SetupState.FirstLaunch;

        public TeamSetup? Setup(TeamSpaceId teamSpaceId) => setups.GetValueOrDefault(teamSpaceId);

        public void Record(TeamSpaceId teamSpaceId, TeamSetup setup) => setups[teamSpaceId] = setup;

        public void Record(TeamSpaceId teamSpaceId, SetupAuthor author, TeamSetup setup) => Journal.Add(teamSpaceId.Value + " by " + author.Name);

        public ValueTask<SetupState> StateAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => ValueTask.FromResult(State(teamSpaceId));

        public ValueTask<TeamSetup?> SetupAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => ValueTask.FromResult(Setup(teamSpaceId));

        public ValueTask RecordAsync(TeamSpaceId teamSpaceId, TeamSetup setup, CancellationToken cancellationToken)
        {
            Record(teamSpaceId, setup);
            return ValueTask.CompletedTask;
        }

        public ValueTask RecordAsync(TeamSpaceId teamSpaceId, SetupAuthor author, TeamSetup setup, CancellationToken cancellationToken)
        {
            Record(teamSpaceId, author, setup);
            return ValueTask.CompletedTask;
        }
    }

    /// <summary>The memory journal of every team space, appended in memory.</summary>
    public sealed class InMemoryMemoryJournal : IMemoryJournalGateway
    {

        public ValueTask RecordAsync(TeamSpaceId teamSpaceId, MemoryEntry entry, string author, CancellationToken cancellationToken)
        {
            Record(teamSpaceId, entry, author);
            return ValueTask.CompletedTask;
        }

        public ValueTask<TeamMemory> MemoryAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => ValueTask.FromResult(Memory(teamSpaceId));
        private readonly List<(TeamSpaceId TeamSpace, MemoryEntry Entry)> entries = [];

        public void Record(TeamSpaceId teamSpaceId, MemoryEntry entry, string author) => entries.Add((teamSpaceId, entry));

        public TeamMemory Memory(TeamSpaceId teamSpaceId) =>
            new(new ValueList<MemoryEntry>(entries.Where(entry => entry.TeamSpace == teamSpaceId).Select(entry => entry.Entry)));

        /// <summary>The value confirmed in these proposals.</summary>
        public void Confirm(string teamSpace, string field, string value, params string[] proposals)
        {
            foreach (var proposal in proposals)
            {
                Record(new TeamSpaceId(teamSpace), MemoryEntry.Confirmed(LearnedValue.Named(field, value)!, proposal), "claire");
            }
        }
    }

    /// <summary>Every branch holds the same three files.</summary>
    private sealed class BranchFiles : IRepositoryContractFilesGateway
    {
        public ValueTask<RepositoryFiles?> FilesOnAsync(RepositoryBranch branch, CancellationToken cancellationToken) =>
            ValueTask.FromResult<RepositoryFiles?>(FilesOn(branch));

        public static RepositoryFiles? FilesOn(RepositoryBranch branch) => new(["README.md", "api/order-api.yaml", "api/shop-api.yaml"], false);
    }

    /// <summary>Every team space's settings name <c>payments/order-api</c> on GitHub.</summary>
    private sealed class NamedRepositories(Func<Task> happen) : ITeamRepositoriesGateway
    {
        public async ValueTask<AllowedRepositories> RepositoriesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
        {
            await happen();
            return new AllowedRepositories([new RepositoryName(Forge.GitHub, "payments/order-api")]);
        }
    }

    /// <summary>The forge opens pull request 43 of its base repository on the branch Foundry chose.</summary>
    private sealed class OpeningForge(List<PullRequestDelivery> asked) : IPullRequestForgeGateway
    {
        public ValueTask<Uri?> AddressOfAsync(Foundry.Domain.SharedKernel.RepositoryName repository, Foundry.Domain.SharedKernel.BranchName head, CancellationToken cancellationToken) =>
            ValueTask.FromResult<Uri?>(new Uri("https://github.com/payments/order-api/pull/43"));

        public ValueTask<OpenedPullRequest> OpenAsync(PullRequestDelivery delivery, CancellationToken cancellationToken)
        {
            asked.Add(delivery);
            return ValueTask.FromResult(new OpenedPullRequest(new Uri("https://github.com/payments/order-api/pull/43"), delivery.Branches.Head, new PullRequestPin("43", new MergeCommit("a1b2c3d"))));
        }
    }

    /// <summary>The forge closes the pull requests it is asked to, unless the test says they are merged.</summary>
    internal sealed class ClosingForge : IPullRequestMergesGateway
    {
        public List<string> Closed { get; } = [];

        public bool Merged { get; set; }

        /// <summary>What happens, once, before the forge closes.</summary>
        public Action? WhenAsked { get; set; }

        public async ValueTask<bool> CloseAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken)
        {
            var happening = WhenAsked;
            WhenAsked = null;
            happening?.Invoke();
            await Task.Delay(1, cancellationToken);
            if (!Merged)
            {
                Closed.Add(pullRequest.Pin().Number);
            }

            return !Merged;
        }

        public ValueTask<ForgePullRequestStatus> StatusOfAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<ForgeMergeResult> MergeAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    /// <summary>One skill of the team space.</summary>
    private sealed class TeamSkillFiles : ITeamSkillFilesGateway
    {
        public ValueTask<IReadOnlyList<SkillReading>> SkillsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<SkillReading>>(
            [
                new(new SkillSource(new SkillPlace(SkillScope.Team, ".foundry/skills/claims-tone/SKILL.md"), SkillVersion.AtCommit("0a1b2c3d4e5f60718293a4b5c6d7e8f901234567")),
                    new SkillContent(new SkillHeading("claims-tone", "Tone of the claims"), "Write as a claims handler.")),
            ]);
    }
}

/// <summary>
/// The real host on a decisions directory of its own, in a temporary folder, where each team space's memory journal is
/// written and read on disk (<c>memory.jsonl</c>, <c>memory-discards.jsonl</c>), so that a test can seed it.
/// </summary>
public sealed class TeamMemoryHost : TeamSpaceHost
{
    public string Decisions { get; } = Directory.CreateTempSubdirectory("foundry-team-memory").FullName;

    protected override IReadOnlyDictionary<string, string> Settings =>
        new Dictionary<string, string> { ["foundry.decisions.directory"] = Decisions };

    /// <summary>The value confirmed in these proposals, as lines of the team space's journal.</summary>
    public void Confirm(string teamSpace, string field, string value, params string[] proposals)
    {
        Directory.CreateDirectory(Path.Combine(Decisions, teamSpace));
        File.AppendAllLines(Path.Combine(Decisions, teamSpace, "memory.jsonl"), proposals.Select(proposal =>
            $$"""{"field":"{{field}}","value":"{{value}}","verdict":"CONFIRMED","proposal":"{{proposal}}","author":"claire","at":"2026-12-04T09:00:00Z"}"""));
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && Directory.Exists(Decisions))
        {
            Directory.Delete(Decisions, recursive: true);
        }
    }
}

/// <summary>
/// The real host on a team spaces directory of its own, in a temporary folder: the company's skill in the directory's own
/// <c>.foundry/skills/</c>, and payments-qa-team's skill, malformed skill and agent in its folder, a git checkout at
/// <see cref="Commit"/>, so that the skills route reads them from disk through <c>FileSystemTeamSkills</c>.
/// </summary>
public sealed class TeamSpaceSkillsHost : TeamSpaceHost
{
    public const string Commit = "a41f9c2e0d4b4a1c9f8e7d6c5b4a39281706f5e4";

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-team-skills").FullName;

    public TeamSpaceSkillsHost()
    {
        Write(".foundry/skills/acme-contract-numbers/SKILL.md",
            "---\nname: acme-contract-numbers\ndescription: Contract numbers in the house format\n---\nEvery `contractNumber` is `CT-2026-000123`.\n");
        Write("payments-qa-team/.foundry/skills/payments-iban-rules/SKILL.md",
            "---\nname: payments-iban-rules\ndescription: Payment references of the payments team\n---\nEvery `paymentReference` is `PAY-FR-` then eight digits.\n");
        Write("payments-qa-team/.foundry/skills/reviewer.agent.md",
            "---\nname: reviewer\ndescription: Reviews values before they are proposed\ntools: ['shell']\n---\nPrefer values a clerk would recognise.\n");
        Write("payments-qa-team/.foundry/skills/broken-skill/SKILL.md", "---\nname: broken-skill\n---\nAlways write broken values.\n");
        Write("payments-qa-team/.git/HEAD", "ref: refs/heads/main\n");
        Write("payments-qa-team/.git/refs/heads/main", Commit + "\n");
    }

    protected override IReadOnlyDictionary<string, string> Settings =>
        new Dictionary<string, string> { ["foundry.team-spaces.directory"] = directory };

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private void Write(string file, string text)
    {
        var path = Path.Combine(directory, file);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }
}

/// <summary>
/// The real host on team spaces and decisions directories of its own, in temporary folders, both empty: every team space
/// is at its first launch, which writes its team folder and appends its line to the setup journal on disk.
/// </summary>
public sealed class FirstLaunchHost : TeamSpaceHost
{
    public string TeamSpaces { get; } = Directory.CreateTempSubdirectory("foundry-first-launch").FullName;

    public string Decisions { get; } = Directory.CreateTempSubdirectory("foundry-first-launch-decisions").FullName;

    protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
    {
        ["foundry.team-spaces.directory"] = TeamSpaces,
        ["foundry.decisions.directory"] = Decisions,
    };

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing)
        {
            return;
        }

        foreach (var directory in new[] { TeamSpaces, Decisions }.Where(Directory.Exists))
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}

/// <summary>The requests of the team space tests: a caller of these groups, in a language, with a JSON body, in a team space it names.</summary>
internal static class TeamSpaceRequests
{
    /// <summary>A group made administrator of the team space, as the Administration records it.</summary>
    public static async Task<string> AdministratorsOfAsync(this FoundryHost host, string teamSpace)
    {
        const string leads = "acme/payments-qa-leads";
        await host.Services.GetRequiredService<IRoleJournalGateway>().RecordAsync(new TeamSpaceId(teamSpace), new RoleDecisionId(Guid.NewGuid()),
            new RoleDecision(new RoleChange(GroupName.Named(leads)!, new RoleReplacement(null, SpaceRole.Administrator)), new RoleTrace("Thomas", DateTimeOffset.UnixEpoch)),
            TestContext.Current.CancellationToken);
        return leads;
    }

    public static async Task<HttpResponseMessage> SendAsync(this FoundryHost host, HttpMethod method, string path, string? groups,
        object? body = null, string? language = null, string? team = null)
    {
        using var client = host.CreateClient();
        using var request = new HttpRequestMessage(method, path);
        if (team is not null)
        {
            request.Headers.Add("Foundry-Team-Space", team);
        }

        if (groups is not null)
        {
            request.Headers.Add(TestIdentity.Header, groups);
        }

        if (language is not null)
        {
            request.Headers.Add("Accept-Language", language);
        }

        if (body is not null)
        {
            request.Content = new StringContent(body as string ?? JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
        }

        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    public static async Task<JsonElement> JsonAsync(this HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

    public static async Task<string> TextAsync(this HttpResponseMessage response) =>
        await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

    /// <summary>
    /// A refusal: an RFC 9457 problem with its status, a title, a detail and its reason; its JSON, for its parameters.
    /// </summary>
    public static async Task<JsonElement> AssertRefusedAsync(this HttpResponseMessage response, System.Net.HttpStatusCode status, string reason)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var refusal = await response.JsonAsync();
        Assert.Equal(((int)status, reason), (refusal.GetProperty("status").GetInt32(), refusal.GetProperty("reason").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(refusal.GetProperty("title").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(refusal.GetProperty("detail").GetString()));
        Assert.Equal(JsonValueKind.Array, refusal.GetProperty("parameters").ValueKind);
        return refusal;
    }

    /// <summary>A request the entry point cannot read: <c>MalformedRequest</c> (400) naming exactly these fields, in this order.</summary>
    public static async Task AssertMalformedAsync(this HttpResponseMessage response, params string[] fields) =>
        Assert.Equal(fields, (await response.AssertRefusedAsync(System.Net.HttpStatusCode.BadRequest, "MalformedRequest")).GetProperty("parameters").Strings());

    public static string[] Strings(this JsonElement array, string? property = null) =>
        [.. array.EnumerateArray().Select(element => (property is null ? element : element.GetProperty(property)).GetString()!)];
}
