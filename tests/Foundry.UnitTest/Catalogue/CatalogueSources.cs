using Foundry.Application.Design.Published;
using Foundry.Application.Design;
using Foundry.Application.TeamSpace;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.ContractAudits;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// In-memory doubles of what the catalogue reads and keeps: Microcks' imported APIs, with the repository of their
/// importer and their import date, and the contract it holds for each of them (none until a scenario gives one), the
/// administrator's bindings, the audit rules each team chose (none until a scenario gives them), and the store of the
/// catalogue. Microcks offers its REST services to every reader (<see cref="IMicrocksContractsGateway.ImportedApisAsync"/>), and
/// its REST, Events and GraphQL services to the catalogue (<see cref="IMicrocksContractsGateway.ServedApisAsync"/>), each with
/// its protocol: a service of another type a scenario imports (gRPC, SOAP) is kept here and never offered. The real
/// Microcks, with its Events and GraphQL services, is read in a container by the integration tests (§11 Tests); the suite
/// of the scenarios runs no container (AGENTS.md). No pull request is open on any repository: no version is proposed. It
/// keeps the operations each pass describes, per version of each API (EP-001-S04) with the traffic counted of them
/// (EP-001-S11), no call counted of any, and the requests of their reviewed examples (EP-001-S08); once Microcks is stopped, it answers no reading of Microcks, as a Microcks out of
/// reach.
/// </summary>
internal sealed class CatalogueSources : IMicrocksContractsGateway, IInstanceBindings, ITeamAuditRulesGateway, ICatalogueStoreGateway, IRepositoryPullRequestsGateway, ITrafficDivergencesGateway, IApiOperationsStoreGateway,
    IOperationTrafficGateway, IMicrocksEventOperationsGateway
{
    public ValueTask<ContractDocument?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromResult<ContractDocument?>(ContractOf(api));

    public ValueTask<IReadOnlyList<PullRequestContract>> ContractsOfAsync(RepositoryName repository, OpenPullRequest pullRequest, CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<PullRequestContract>>([]);

    public ValueTask<IReadOnlyList<ImportedApi>> ImportedApisAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<ImportedApi>>(ImportedApis());

    public ValueTask<IReadOnlyList<OpenPullRequest>> OpenOnAsync(RepositoryName repository, CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<OpenPullRequest>>([]);

    public ValueTask<PullRequestOutcome?> OutcomeOfAsync(RepositoryName repository, int number, CancellationToken cancellationToken) =>
        ValueTask.FromResult<PullRequestOutcome?>(null);

    public ValueTask<IReadOnlyList<ImportedApi>> ServedApisAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<ImportedApi>>(microcksStopped ? throw new MicrocksUnavailableException() : [.. imported]);

    private readonly List<ImportedApi> imported = [];
    private readonly Dictionary<ApiIdentity, DateTimeOffset> others = [];
    private readonly Dictionary<ApiIdentity, ContractDocument> contracts = [];
    private readonly List<TeamBinding> bindings = [];
    private readonly Dictionary<TeamSpaceId, AuditRuleChoices> rules = [];
    private readonly Dictionary<ApiIdentity, CatalogueOperationDescription> operations = [];
    private readonly Dictionary<ApiIdentity, OperationsTraffic> traffic = [];
    private readonly Dictionary<ApiIdentity, IReadOnlyList<ImportedExampleRequest>> requests = [];
    private readonly List<CountedApiDivergences> counted = [];
    private readonly Dictionary<ApiIdentity, IReadOnlyList<string>> events = [];
    private readonly Dictionary<ApiIdentity, string> eventContracts = [];
    private InternalCatalogue? kept;
    private bool microcksStopped;

    public void ImportApi(ImportedApi api) => imported.Add(api);

    /// <summary>A service of a type the catalogue never lists (gRPC, SOAP) Microcks holds: never offered.</summary>
    public void ImportOtherService(ApiIdentity service, DateTimeOffset importedAt) => others[service] = importedAt;

    /// <summary>The contract Microcks holds for this API from now on, as a team's pipeline imports it.</summary>
    public void Hold(ApiIdentity api, ContractDocument contract) => contracts[api] = contract;

    public void Bind(TeamBinding binding) => bindings.Add(binding);

    /// <summary>The audit rules this team chose (its <c>.foundry/rules/audit.yaml</c>).</summary>
    public void Rules(TeamSpaceId team, AuditRuleChoices choices) => rules[team] = choices;

    /// <summary>Microcks no longer answers: every reading of it fails as a Microcks out of reach.</summary>
    public void StopMicrocks() => microcksStopped = true;

    public IReadOnlyList<ImportedApi> ImportedApis() =>
        microcksStopped ? throw new MicrocksUnavailableException() : [.. imported.Where(api => api.Protocol == ImportedApiProtocol.Rest)];


    public ContractDocument? ContractOf(ApiIdentity api) => microcksStopped ? throw new MicrocksUnavailableException() : contracts.GetValueOrDefault(api);

    public ValueTask<RepositoryOwners> OwnersAsync(CancellationToken cancellationToken) => new(new RepositoryOwners(bindings));

    public ValueTask<AuditRuleChoices?> ReadAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Read(teamSpaceId));

    public AuditRuleChoices? Read(TeamSpaceId teamSpaceId) => rules.GetValueOrDefault(teamSpaceId);




    public Task WriteAsync(InternalCatalogue catalogue, CancellationToken cancellationToken)
    {
        kept = catalogue;
        return Task.CompletedTask;
    }

    public Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult(kept);

    public Task WriteAsync(
        ApiIdentity api, CatalogueOperationDescription described, OperationsTraffic observed, IReadOnlyList<ImportedExampleRequest> requests,
        CancellationToken cancellationToken)
    {
        operations[api] = described;
        traffic[api] = observed;
        this.requests[api] = requests;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<ImportedExampleRequest>> ExampleRequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        Task.FromResult(requests.GetValueOrDefault(api) ?? []);

    public Task<IReadOnlyList<CatalogueAnswer>> AnswersOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<CatalogueAnswer>>([]);

    public Task<CatalogueOperationDescription?> ReadAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        Task.FromResult(operations.GetValueOrDefault(api));

    public Task<OperationsTraffic?> TrafficOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        Task.FromResult(traffic.GetValueOrDefault(api));

    /// <summary>No call counted of any operation: the pages of these scenarios show every operation not observed.</summary>
    ValueTask<IReadOnlyList<ObservedApiTraffic>> IOperationTrafficGateway.CountedUntilAsync(DateTimeOffset pass, CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<ObservedApiTraffic>>([]);

    /// <summary>The operations Microcks serves for this Events API (EP-001-S24).</summary>
    public void Serve(ApiIdentity api, IReadOnlyList<string> operations) => events[api] = operations;

    public ValueTask<IReadOnlyList<string>> EventOperationsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        microcksStopped ? throw new MicrocksUnavailableException() : ValueTask.FromResult(events.GetValueOrDefault(api) ?? []);

    /// <summary>The AsyncAPI contract Microcks holds for this Events API.</summary>
    public void HoldEvents(ApiIdentity api, string contract) => eventContracts[api] = contract;

    public ValueTask<ContractDocument?> EventContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromResult(eventContracts.TryGetValue(api, out var contract) ? new ContractDocument("asyncapi.yaml", contract) : null);

    /// <summary>The divergences counted in the traffic of this API, as Test design would count them; none until a scenario gives them.</summary>
    public void Count(CountedApiDivergences divergences) => counted.Add(divergences);

    /// <summary>The traffic counted for the APIs a scenario gives, none otherwise: then the catalogue shows no divergence.</summary>
    public ValueTask<IReadOnlyList<CountedApiDivergences>> CountedUntilAsync(DateTimeOffset pass, CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<CountedApiDivergences>>([.. counted]);
}

/// <summary>The clock of the pass of the catalogue: 2026-12-09 at 10:20 UTC, after every import of the scenarios.</summary>
internal sealed class PassClock : TimeProvider
{
    public static readonly DateTimeOffset Now = new(2026, 12, 9, 10, 20, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => Now;
}
