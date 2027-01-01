using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design.Published;
using Foundry.Application.Design;
using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Application.ContractAudits;
using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.ContractAudits;

/// <summary>
/// In-memory doubles of every gateway the audit reaches: Microcks, the forge, the team folders, the administrator's
/// bindings, the outline reader, the audit store, the audit log and the clock. The real adapters are proven by the
/// infrastructure tests (<c>YamlContractOutlinesTests</c>) and, against Microcks in a container, by the integration tests.
/// </summary>
internal class InMemorySources :
    IMicrocksContractsGateway,
    IRepositoryContractFilesGateway,
    IRepositoryContractsGateway,
    ITeamSetupsGateway,
    ITeamBindings,
    ITeamRepositoryBindings,
    IInstanceBindings,
    IContractOutlines,
    IContractAuditsGateway,
    IContractAuditLog,
    ITeamAuditRulesGateway
{
    public ValueTask<ContractDocument?> ContractAtAsync(ContractLocation location, CancellationToken cancellationToken) =>
        ValueTask.FromResult<ContractDocument?>(ContractAt(location));

    public ValueTask<ContractDocument?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromResult<ContractDocument?>(ContractOf(api));

    public ValueTask<RepositoryFiles?> FilesOnAsync(RepositoryBranch branch, CancellationToken cancellationToken) =>
        ValueTask.FromResult<RepositoryFiles?>(FilesOn(branch));

    public ValueTask<IReadOnlyList<ImportedApi>> ImportedApisAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<ImportedApi>>(ImportedApis());

    public ValueTask<IReadOnlyList<ImportedApi>> ServedApisAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<ImportedApi>>(ImportedApis());

    public static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-12-03T14:02:00Z", System.Globalization.CultureInfo.InvariantCulture);

    private const string Broken = "openapi: 3.0.3 # broken";
    private const string Twice = "openapi: 3.0.3 # a key written twice";

    /// <summary>The repository of the APIs whose importer no scenario names, bound to the teams of these scenarios.</summary>
    private static readonly RepositoryName TeamRepository = new(Forge.GitHub, "scenarios/contracts");

    private static readonly IReadOnlyList<TeamBinding> TeamBindings =
        [.. new[] { "payments-team", "orders-team", "claims-team", "shop-team" }.Select(team => new TeamBinding(new TeamSpaceId(team), new RepositoryScope(Forge.GitHub, TeamRepository.Value)))];

    private readonly Dictionary<ApiIdentity, ContractDocument> imported = [];
    private readonly Dictionary<ContractLocation, ContractDocument> files = [];
    private readonly Dictionary<TeamSpaceId, TeamSetup> setups = [];
    private readonly Dictionary<TeamSpaceId, List<RepositoryScope>> bindings = [];
    private readonly Dictionary<ApiIdentity, RepositoryName> importers = [];
    private readonly Dictionary<ApiIdentity, List<string>> labels = [];
    private readonly Dictionary<string, ContractOutline> outlines = [];
    private readonly Dictionary<TeamSpaceId, List<ContractAudited>> audits = [];
    private readonly Dictionary<TeamSpaceId, RepositoryName> repositoriesReadByAudit = [];
    private readonly List<RepositoryName> read = [];
    private readonly Dictionary<TeamSpaceId, AuditRuleChoices> rules = [];
    private bool microcksStopped;
    private bool contractsWithheld;

    public List<string> Left { get; } = [];

    public void ImportApi(ApiIdentity api, string artifact, string content, ContractOutline outline)
    {
        imported[api] = new ContractDocument(artifact, content);
        outlines[content] = outline;
    }

    public void Commit(ContractLocation location, string content, ContractOutline outline)
    {
        files[location] = new ContractDocument(location.Path.Value, content);
        outlines[content] = outline;
    }

    /// <summary>The file is deleted from the repository since it was audited.</summary>
    public void Delete(ContractLocation location) => files.Remove(location);

    public void SetUp(TeamSpaceId teamSpaceId, TeamSetup setup) => setups[teamSpaceId] = setup;

    public void Bind(TeamSpaceId teamSpaceId, RepositoryScope scope)
    {
        if (!bindings.TryGetValue(teamSpaceId, out var scopes))
        {
            bindings[teamSpaceId] = scopes = [];
        }
        scopes.Add(scope);
    }

    /// <summary>A contract whose outline fails with an unexpected error.</summary>
    public void ImportBroken(ApiIdentity api, string artifact) => imported[api] = new ContractDocument(artifact, Broken);

    /// <summary>A contract the outline refuses: a key written twice in one mapping.</summary>
    public void ImportTwice(ApiIdentity api, string artifact) => imported[api] = new ContractDocument(artifact, Twice);

    /// <summary>The team sets this rule at this level in its <c>.foundry/rules/audit.yaml</c>.</summary>
    public void SetRule(TeamSpaceId teamSpaceId, string rule, string level, int version)
    {
        var chosen = rules.GetValueOrDefault(teamSpaceId) ?? new AuditRuleChoices(version, [], new Dictionary<string, string>());
        var levels = new Dictionary<string, string>(chosen.Levels) { [rule] = level };
        rules[teamSpaceId] = new AuditRuleChoices(version, chosen.Sets, levels);
    }

    /// <summary>The team turns on this set of rules in its <c>.foundry/rules/audit.yaml</c>.</summary>
    public void EnableSet(TeamSpaceId teamSpaceId, string set, int version)
    {
        var chosen = rules.GetValueOrDefault(teamSpaceId) ?? new AuditRuleChoices(version, [], new Dictionary<string, string>());
        rules[teamSpaceId] = new AuditRuleChoices(version, [.. chosen.Sets, set], chosen.Levels);
    }

    public ValueTask<AuditRuleChoices?> ReadAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Read(teamSpaceId));

    public AuditRuleChoices? Read(TeamSpaceId teamSpaceId) => rules.GetValueOrDefault(teamSpaceId);

    public void Unbind(TeamSpaceId teamSpaceId) => bindings.Remove(teamSpaceId);

    public void StopMicrocks() => microcksStopped = true;

    /// <summary>Microcks still lists its APIs but no longer delivers their contracts: it does not answer that read.</summary>
    public void WithholdContracts() => contractsWithheld = true;

    /// <summary>Microcks answers every read again.</summary>
    public void AnswerAgain() => (microcksStopped, contractsWithheld) = (false, false);

    public IReadOnlyList<RepositoryName> RepositoriesRead() => [.. read];

    /// <summary>The API's main artifact is imported into Microcks from this repository.</summary>
    public void ImportFrom(ApiIdentity api, RepositoryName repository) => importers[api] = repository;

    /// <summary>A label of the API, <c>key=value</c>, as its APIMetadata sets it in Microcks.</summary>
    public void Label(ApiIdentity api, string label)
    {
        if (!labels.TryGetValue(api, out var written))
        {
            labels[api] = written = [];
        }

        written.Add(label);
    }

    /// <summary>Its REST APIs: the double serves no Events nor GraphQL API.</summary>

    public IReadOnlyList<ImportedApi> ImportedApis()
    {
        AnswerIfRunning();
        return [.. imported.Keys.Select(api => new ImportedApi(api, [importers.GetValueOrDefault(api, TeamRepository)], labels.GetValueOrDefault(api) ?? []))];
    }

    public ContractDocument? ContractOf(ApiIdentity api)
    {
        AnswerIfRunning();
        return contractsWithheld ? throw new MicrocksUnavailableException() : imported.GetValueOrDefault(api);
    }

    public RepositoryFiles? FilesOn(RepositoryBranch branch)
    {
        read.Add(branch.Repository);
        return new RepositoryFiles([.. files.Keys.Where(location => location.Branch == branch).Select(location => location.Path.Value)], false);
    }

    public ContractDocument? ContractAt(ContractLocation location)
    {
        read.Add(location.Branch.Repository);
        return files.GetValueOrDefault(location);
    }

    public SetupState State(TeamSpaceId teamSpaceId) => setups.ContainsKey(teamSpaceId) ? SetupState.SetUp : SetupState.FirstLaunch;

    public TeamSetup? Setup(TeamSpaceId teamSpaceId) => setups.GetValueOrDefault(teamSpaceId);

    public void Record(TeamSpaceId teamSpaceId, TeamSetup setup) => setups[teamSpaceId] = setup;

    public ValueTask<SetupState> StateAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => ValueTask.FromResult(State(teamSpaceId));

    public ValueTask<TeamSetup?> SetupAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => ValueTask.FromResult(Setup(teamSpaceId));

    public ValueTask RecordAsync(TeamSpaceId teamSpaceId, TeamSetup setup, CancellationToken cancellationToken)
    {
        Record(teamSpaceId, setup);
        return ValueTask.CompletedTask;
    }

    public ValueTask<BoundRepositories> RepositoriesOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => new(new BoundRepositories(bindings.GetValueOrDefault(teamSpaceId) ?? []));

    public async ValueTask<bool> CoversAsync(TeamSpaceId teamSpaceId, RepositoryName repository, CancellationToken cancellationToken) =>
        (await RepositoriesOfAsync(teamSpaceId, cancellationToken)).Covers(repository);

    public ValueTask<RepositoryOwners> OwnersAsync(CancellationToken cancellationToken) => ValueTask.FromResult<RepositoryOwners>(
        new([.. TeamBindings, .. bindings.SelectMany(bound => bound.Value.Select(scope => new TeamBinding(bound.Key, scope)))]));

    public ContractOutline Outline(string content) => content switch
    {
        Twice => throw new ContractNotReadableException(ContractNotReadableReason.DuplicateKey),
        Broken => throw new InvalidOperationException("The outline of a broken contract fails"),
        _ => outlines[content],
    };

    public void Replace(TeamSpaceId teamSpaceId, SourceKind source, RepositoryName? readFrom, IReadOnlyList<ContractAudited> audited)
    {
        if (source == SourceKind.Git)
        {
            Remember(teamSpaceId, readFrom);
        }
        if (!audits.TryGetValue(teamSpaceId, out var space))
        {
            audits[teamSpaceId] = space = [];
        }
        space.RemoveAll(previous => previous.Source() == source || audited.Any(audit => audit.Key() == previous.Key()));
        space.AddRange(audited);
    }

    public AuditsKept Kept(TeamSpaceId teamSpaceId) =>
        new([.. audits.GetValueOrDefault(teamSpaceId) ?? []], repositoriesReadByAudit.GetValueOrDefault(teamSpaceId));

    public ValueTask ReplaceAsync(
        TeamSpaceId teamSpaceId, SourceKind source, RepositoryName? readFrom, IReadOnlyList<ContractAudited> audited, CancellationToken cancellationToken)
    {
        Replace(teamSpaceId, source, readFrom, audited);
        return ValueTask.CompletedTask;
    }

    public ValueTask<AuditsKept> KeptAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Kept(teamSpaceId));

    public void LeftOut(string key, string reason) => Left.Add(key + ": " + reason);

    private void Remember(TeamSpaceId teamSpaceId, RepositoryName? readFrom)
    {
        if (readFrom is null)
        {
            repositoriesReadByAudit.Remove(teamSpaceId);
            return;
        }
        repositoriesReadByAudit[teamSpaceId] = readFrom;
    }

    private void AnswerIfRunning()
    {
        if (microcksStopped)
        {
            throw new MicrocksUnavailableException();
        }
    }
}

/// <summary>A clock stopped at <see cref="InMemorySources.Now"/>.</summary>
internal sealed class StoppedClock : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => InMemorySources.Now;
}
