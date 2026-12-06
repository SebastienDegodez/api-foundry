using System.Globalization;
using Foundry.Application.ContractAudits;
using Foundry.Application.Shared.ContractCompatibility;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.ContractCorrection;

/// <summary>
/// Ports CorrectionSources.java: in-memory doubles of every gateway a contract correction reaches: Microcks, the forge's
/// files, the team folders, the administrator's bindings, the outline reader, the audit store and clock, the YAML editor
/// and the shape reader. The editor answers the revised text a scenario registers for a content and records the edits it
/// is given; any other content comes back unchanged with every edit refused. The shape reader answers the shape a scenario
/// registers for a content, an empty one otherwise. Java's double is also the team's allowed repositories
/// (<c>TeamRepositories</c>) and the forge that opens pull requests (<c>PullRequestForge</c>): only the pull request of the
/// correction reads them (<c>OpenContractCorrectionPullRequest</c>, EP-011-S13 #312, not ported), so they are left out
/// until it is. The real editor is proven line by line by the infrastructure tests; the forges and Microcks by the
/// integration tests (§11 Tests).
/// </summary>
internal sealed class CorrectionSources :
    TimeProvider,
    IMicrocksContractsGateway,
    IRepositoryContractFilesGateway,
    IRepositoryContractsGateway,
    ITeamSetupsGateway,
    ITeamBindings,
    IInstanceBindings,
    IContractOutlines,
    IContractAuditsGateway,
    IContractAuditLog,
    IContractEditor,
    IContractShapes
{
    public static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-12-03T14:02:00Z", CultureInfo.InvariantCulture);

    private readonly OrderedDictionary<ApiIdentity, ContractDocument> imported = [];
    private readonly OrderedDictionary<ContractLocation, ContractDocument> files = [];
    private readonly Dictionary<TeamSpaceId, TeamSetup> setups = [];
    private readonly Dictionary<TeamSpaceId, List<RepositoryScope>> bindings = [];
    private readonly Dictionary<ApiIdentity, RepositoryName> importers = [];
    private readonly Dictionary<ApiIdentity, List<string>> labels = [];
    private readonly Dictionary<string, ContractOutline> outlines = [];
    private readonly Dictionary<string, string> revisions = [];
    private readonly Dictionary<string, ContractShape> shapes = [];
    private readonly List<string> unreadable = [];
    private readonly Dictionary<TeamSpaceId, OrderedDictionary<string, ContractAudited>> audits = [];
    private readonly Dictionary<TeamSpaceId, RepositoryName> repositoriesRead = [];
    private readonly List<RepositoryName> read = [];
    private readonly List<IReadOnlyList<IContractEdit>> edits = [];
    private bool microcksDown;

    /// <summary>Microcks stops answering: its imported APIs cannot be read.</summary>
    public void StopMicrocks() => microcksDown = true;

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

    public void Delete(ContractLocation location) => files.Remove(location);

    /// <summary>The text the editor answers for this content.</summary>
    public void Revise(string content, string revised) => revisions[content] = revised;

    /// <summary>A content the shape reader cannot read.</summary>
    public void Unreadable(string content) => unreadable.Add(content);

    /// <summary>The shape the shape reader answers for this content.</summary>
    public void Shape(string content, ContractShape shape) => shapes[content] = shape;

    public void SetUp(TeamSpaceId teamSpaceId, TeamSetup setup) => setups[teamSpaceId] = setup;

    public void Bind(TeamSpaceId teamSpaceId, RepositoryScope scope)
    {
        if (!bindings.TryGetValue(teamSpaceId, out var scopes))
        {
            bindings[teamSpaceId] = scopes = [];
        }
        scopes.Add(scope);
    }

    public IReadOnlyList<RepositoryName> RepositoriesRead() => [.. read];

    public IReadOnlyList<IReadOnlyList<IContractEdit>> Edits() => [.. edits];

    public IReadOnlyList<ImportedApi> ImportedApis()
    {
        if (microcksDown)
        {
            throw new MicrocksUnavailableException();
        }
        return [.. imported.Keys.Select(api => new ImportedApi(
            api, importers.TryGetValue(api, out var importer) ? [importer] : [], labels.GetValueOrDefault(api) ?? []))];
    }

    public ContractDocument? ContractOf(ApiIdentity api) => imported.GetValueOrDefault(api);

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

    public BoundRepositories RepositoriesOf(TeamSpaceId teamSpaceId) => new(bindings.GetValueOrDefault(teamSpaceId) ?? []);

    /// <summary>A label of the API, <c>key=value</c>, as its APIMetadata sets it in Microcks.</summary>
    public void Label(ApiIdentity api, string label)
    {
        if (!labels.TryGetValue(api, out var written))
        {
            labels[api] = written = [];
        }
        written.Add(label);
    }

    /// <summary>The API's main artifact is imported into Microcks from this repository.</summary>
    public void ImportFrom(ApiIdentity api, RepositoryName repository) => importers[api] = repository;

    public RepositoryOwners Owners() =>
        new(bindings.SelectMany(bound => bound.Value.Select(scope => new TeamBinding(bound.Key, scope))));

    /// <summary>The outline registered for this content; Java's map answers null for any other, and the caller fails on it.</summary>
    public ContractOutline Outline(string content) => outlines[content];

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
        foreach (var key in space.Where(previous => previous.Value.Source() == source).Select(previous => previous.Key).ToList())
        {
            space.Remove(key);
        }
        foreach (var audit in audited)
        {
            space[audit.Key()] = audit;
        }
    }

    public AuditsKept Kept(TeamSpaceId teamSpaceId) =>
        new([.. audits.GetValueOrDefault(teamSpaceId)?.Values ?? Enumerable.Empty<ContractAudited>()], repositoriesRead.GetValueOrDefault(teamSpaceId));

    /// <summary>Java's handler logs a contract left out to its System.Logger; the scenarios read nothing of it.</summary>
    public void LeftOut(string key, string reason)
    {
    }

    public override DateTimeOffset GetUtcNow() => Now;

    public EditedContract Edit(string content, IReadOnlyList<IContractEdit> given)
    {
        edits.Add([.. given]);
        return revisions.TryGetValue(content, out var revised) ? new EditedContract(revised, []) : new EditedContract(content, [.. given]);
    }

    public ContractShape Shape(string content)
    {
        if (unreadable.Contains(content))
        {
            throw new ContractNotReadableException(ContractNotReadableReason.TooLarge);
        }
        return shapes.GetValueOrDefault(content) ?? new ContractShape(new ContractVersion(string.Empty), new ShapeFacts([]));
    }

    private void Remember(TeamSpaceId teamSpaceId, RepositoryName? readFrom)
    {
        if (readFrom is null)
        {
            repositoriesRead.Remove(teamSpaceId);
            return;
        }
        repositoriesRead[teamSpaceId] = readFrom;
    }
}
