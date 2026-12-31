using Foundry.Application.Design.Published;
using Foundry.Application.Design;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.TrafficReception;

/// <summary>
/// In-memory doubles of the contract sources of a team space: Microcks, the forge, the team setups and the administrator's
/// bindings. The real adapters are proven by the infrastructure tests and, against Microcks in a container, by the
/// integration tests (§11 Tests). A commit and a setup come with the scenarios that read a repository.
/// </summary>
internal sealed class InMemoryContracts :
    IMicrocksContractsGateway,
    IRepositoryContractFilesGateway,
    IRepositoryContractsGateway,
    ITeamSetupsGateway,
    ITeamBindings,
    ITeamRepositoryBindings,
    IInstanceBindings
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
        ValueTask.FromResult<IReadOnlyList<ImportedApi>>([.. ImportedApis(), .. schemas.Keys.Select(GraphQlApi)]);

    public ValueTask<ContractDocument?> ExampleContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromResult(schemas.GetValueOrDefault(api) ?? ContractOf(api));

    /// <summary>The repository of the APIs whose importer no scenario names, bound to the teams of these scenarios.</summary>
    private static readonly RepositoryName TeamRepository = new(Forge.GitHub, "scenarios/contracts");

    private static readonly IReadOnlyList<TeamBinding> TeamBindings =
        [.. new[] { "payments-team", "orders-team", "shop-team" }.Select(team => new TeamBinding(new TeamSpaceId(team), new RepositoryScope(Forge.GitHub, TeamRepository.Value)))];

    private readonly OrderedDictionary<ApiIdentity, ContractDocument> imported = [];
    private readonly OrderedDictionary<ContractLocation, ContractDocument> files = [];
    private readonly Dictionary<TeamSpaceId, TeamSetup> setups = [];
    private readonly Dictionary<TeamSpaceId, List<RepositoryScope>> bindings = [];
    private readonly Dictionary<ApiIdentity, RepositoryName> importers = [];
    private readonly OrderedDictionary<ApiIdentity, ContractDocument?> schemas = [];
    private readonly Dictionary<ApiIdentity, IReadOnlyList<string>> labels = [];
    private readonly Dictionary<ApiName, TeamSpaceId> assigned = [];
    private bool microcksDown;

    public void ImportApi(ApiIdentity api, ContractDocument document) => imported[api] = document;

    /// <summary>The API is a GraphQL one: the REST readings never list it.</summary>
    public void ImportGraphQl(ApiIdentity api, ContractDocument? schema) => schemas[api] = schema;

    public void Label(ApiIdentity api, string label) => labels[api] = [label];

    /// <summary>An administrator gave this API to that team, whatever its repository tells.</summary>
    public void Assign(ApiName api, TeamSpaceId teamSpaceId) => assigned[api] = teamSpaceId;

    /// <summary>The document is committed at that location of its repository.</summary>
    public void Commit(ContractLocation location, ContractDocument document) => files[location] = document;

    public void Bind(TeamSpaceId teamSpaceId, RepositoryScope scope)
    {
        if (!bindings.TryGetValue(teamSpaceId, out var scopes))
        {
            bindings[teamSpaceId] = scopes = [];
        }
        scopes.Add(scope);
    }

    /// <summary>Microcks no longer answers: every read of its APIs fails.</summary>
    public void StopMicrocks() => microcksDown = true;

    /// <summary>The API's main artifact is imported into Microcks from this repository.</summary>
    public void ImportFrom(ApiIdentity api, RepositoryName repository) => importers[api] = repository;

    private ImportedApi GraphQlApi(ApiIdentity api) =>
        new(api, [importers.GetValueOrDefault(api, TeamRepository)], labels.GetValueOrDefault(api, [])) { Protocol = ImportedApiProtocol.GraphQl };

    /// <summary>Its REST APIs: the double serves no Events API.</summary>
    public IReadOnlyList<ImportedApi> ImportedApis() => microcksDown
        ? throw new MicrocksUnavailableException()
        : [.. imported.Keys.Select(api => new ImportedApi(api, [importers.GetValueOrDefault(api, TeamRepository)], []))];

    public ContractDocument? ContractOf(ApiIdentity api) => imported.GetValueOrDefault(api);

    public RepositoryFiles? FilesOn(RepositoryBranch branch) =>
        new([.. files.Keys.Where(location => location.Branch == branch).Select(location => location.Path.Value)], false);

    public ContractDocument? ContractAt(ContractLocation location) => files.GetValueOrDefault(location);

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
        new RepositoryOwners([.. TeamBindings, .. bindings.SelectMany(bound => bound.Value.Select(scope => new TeamBinding(bound.Key, scope)))]).Assigning(new AssignedApis(assigned)));
}
