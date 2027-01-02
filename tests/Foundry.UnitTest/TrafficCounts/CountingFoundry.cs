using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.TeamSpace;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Microcks;
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Application.Traffic;
using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.UnitTest.ContractCorrection;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TrafficReception;
using ContractReferences = Foundry.Domain.Contract.ContractReferences;
using Foundry.Application.TeamSpace;

namespace Foundry.UnitTest.TrafficCounts;

/// <summary>
/// Foundry as the composition root wires the traffic counts, on the clock of the scenarios: one replica started at a time,
/// which keeps the traffic it receives in memory and, every <see cref="Pass"/> since its start, counts it
/// (<see cref="CountObservedTrafficUseCase"/>) then forgets what expired (<see cref="ForgetExpiredTrafficUseCase"/>); the
/// projector, which keeps what Microcks holds (<see cref="KeepMicrocksReadingUseCase"/>) and sums the counts at the start of the replica and at each pass (<see cref="SumTrafficCountsUseCase"/>);
/// and the team space, which reads them (<see cref="ReadTrafficCountsUseCase"/>). A clean stop counts one last time; the
/// replica that starts after it has a memory of its own, empty, and a name of its own; only the shared volume outlives it.
/// Microcks and the bindings are the in-memory <see cref="CorrectionSources"/>, the contracts those the in-memory contract
/// reader holds; no person decided any path pattern.
/// </summary>
internal sealed class CountingFoundry
{
    /// <summary>The step of the counting passes and of the projector.</summary>
    public static readonly TimeSpan Pass = TimeSpan.FromMinutes(10);

    private readonly CorrectionSources sources = new();
    private readonly InMemoryContractReader contractReader = new();
    private readonly ITeamContractSources teamContracts;
    private Replica? replica;
    private int starts;
    private DateTimeOffset nextPass;
    private Silence? silence;
    private Silence? forgeSilence;

    private readonly IMicrocksContractsGateway microcks;
    private readonly IMicrocksLastReadingGateway lastReading = new MicrocksLastReading(new InMemoryMicrocksDocuments());
    private readonly ITeamContractSources countedContracts;
    private readonly IMicrocksContractsGateway countedLabels;

    /// <summary>Foundry reading the in-memory Microcks, or composed with none.</summary>
    public CountingFoundry(bool withMicrocks = true)
    {
        microcks = withMicrocks ? sources : new NoMicrocks();
        teamContracts = ContractsOf(microcks);
        countedContracts = withMicrocks ? ContractsOf(new MicrocksOrLastReading(microcks, lastReading)) : teamContracts;
        countedLabels = withMicrocks ? new MicrocksOrLastReading(new MicrocksLabels(this), lastReading) : microcks;
    }

    private TeamContractSourcesReader ContractsOf(IMicrocksContractsGateway read) => new(
        new OwnedApis(read, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources)), new InMemoryContractReader()),
        read,
        new TeamDeclaredContractFiles(new TeamSpaceContracts(sources)),
        sources,
        new Repositories(this),
        new Repositories(this));

    /// <summary>The field divergence sources the counts read, over the exchanges of one replica.</summary>
    internal ITrafficDesignSources Divergences(IObservedExchanges observed) =>
        new TrafficDesignSourceReader(
            countedContracts,
            contractReader,
            countedLabels,
            new TeamTrafficMappings(new TeamSpaceMappings(new NoTeamMappings(), new NoTrafficMappings())),
            observed,
            new NoPathDecisions());

    public CountingClock Clock { get; } = new(DateTimeOffset.UnixEpoch);

    public TeamTrafficSettings Settings { get; } = new();

    public SharedCountsVolume Volume { get; } = new();

    private Replica Started => replica ?? throw new InvalidOperationException("Foundry was not started");

    /// <summary>Imports that API in Microcks from that repository, which the scope bound to its team holds, its contract read as given.</summary>
    public void ImportApi(ApiIdentity api, RestContract contract, TeamSpaceId team, RepositoryName repository, RepositoryScope scope)
    {
        var artifact = api.Name.Value + "-" + api.Version.Value + ".yaml";
        sources.ImportApi(api, artifact, "contrat " + api.DisplayName(), new ContractOutline(
            api, new OutlineBody(new OperationOutlines([]), new ContractTerms(new ContractReferences([], []), new PropertyNames([])))));
        contractReader.Prepare(artifact, contract);
        sources.ImportFrom(api, repository);
        sources.Bind(team, scope);
    }

    /// <summary>Binds the flow of that service to that API by the label of its Microcks metadata.</summary>
    public void BindFlow(ApiIdentity api, string service) => sources.Label(api, "foundry-service-name=" + service);

    /// <summary>Commits that contract at that path of that repository, which the team declares and the scope bound to it covers.</summary>
    public void CommitApi(RestContract contract, TeamSpaceId team, RepositoryName repository, RepositoryScope scope, string path)
    {
        sources.Bind(team, scope);
        sources.Record(team, new TeamSetup(new ContractSource(repository, new ContractFilePattern(path)), new DeliveryPlan(DeliveryChannel.Named("zip"), null)));
        sources.Commit(
            new ContractLocation(new RepositoryBranch(repository, new BranchName("main")), new ContractPath(path)),
            "contrat " + contract.Api.DisplayName(),
            new ContractOutline(contract.Api, new OutlineBody(new OperationOutlines([]), new ContractTerms(new ContractReferences([], []), new PropertyNames([])))));
        contractReader.Prepare(path, contract);
    }

    /// <summary>That contract leaves its repository.</summary>
    public void DeleteApi(RepositoryName repository, string path) =>
        sources.Delete(new ContractLocation(new RepositoryBranch(repository, new BranchName("main")), new ContractPath(path)));

    /// <summary>Microcks tells that this API comes from that repository, whose team owns it.</summary>
    public void ImportFrom(ApiIdentity api, RepositoryName repository) => sources.ImportFrom(api, repository);

    /// <summary>A label of that API in its Microcks metadata, <c>key=value</c>.</summary>
    public void Label(ApiIdentity api, string label) => sources.Label(api, label);

    /// <summary>Microcks leaves these reads of the counting passes unanswered from that moment until that other one.</summary>
    public void SilenceMicrocks(DateTimeOffset from, DateTimeOffset until, MicrocksReads reads = MicrocksReads.Every) => silence = new Silence(from, until, reads);

    /// <summary>The forge of the repositories leaves the reads of the counting passes unanswered from that moment until that other one.</summary>
    public void SilenceTheForge(DateTimeOffset from, DateTimeOffset until) => forgeSilence = new Silence(from, until, MicrocksReads.Every);

    /// <summary>All the traffic of this team space leaves the replica, as the bound of the traffic kept makes it.</summary>
    public void Forget(TeamSpaceId teamSpaceId) => Started.Traffic.Evict(teamSpaceId);

    /// <summary>The team spaces the replica keeps calls waiting of.</summary>
    public IReadOnlyCollection<TeamSpaceId> Waiting => Started.Waiting;

    /// <summary>How many times the files of a repository were asked for.</summary>
    public int ForgeReads { get; private set; }

    /// <summary>Starts a replica at that moment; the projector sums the counts at its start.</summary>
    public async Task Start(DateTimeOffset at)
    {
        Clock.Now = at;
        starts++;
        replica = new Replica(this, "replica-" + starts);
        nextPass = at + Pass;
        await Project();
    }

    /// <summary>The replica receives that export of a Collector at that moment, after the passes due before it.</summary>
    public async Task Receive(DateTimeOffset at, TeamSpaceId teamSpaceId, string service, IEnumerable<ReplicaTraffic.ServerCall> calls)
    {
        await AdvanceTo(at);
        Started.Traffic.Export(teamSpaceId, service, calls);
    }

    /// <summary>The replica receives these calls of a HAR file a person imports at that moment, after the passes due before it.</summary>
    public async Task Import(DateTimeOffset at, TeamSpaceId teamSpaceId, IEnumerable<ReplicaTraffic.ServerCall> calls)
    {
        await AdvanceTo(at);
        Started.Traffic.Import(teamSpaceId, calls);
    }

    /// <summary>The replica receives that export of spans at that moment, after the passes due before it.</summary>
    public async Task Receive(DateTimeOffset at, TeamSpaceId teamSpaceId, IEnumerable<Domain.Traffic.Span> spans)
    {
        await AdvanceTo(at);
        Started.Traffic.Export(teamSpaceId, spans);
    }

    /// <summary>Lets the time pass until that moment, each pass due running at its time.</summary>
    public async Task AdvanceTo(DateTimeOffset at)
    {
        while (nextPass <= at)
        {
            Clock.Now = nextPass;
            ApplySilence();
            await Started.CountThenForget();
            await Project();
            nextPass += Pass;
        }
        Clock.Now = at;
    }

    /// <summary>Stops the replica cleanly at that moment, which counts one last time, then starts a new one (same version).</summary>
    public async Task Restart(DateTimeOffset at)
    {
        await AdvanceTo(at);
        ApplySilence();
        await Started.Count();
        await Start(at);
    }

    /// <summary>The team space opens its traffic counts.</summary>
    public async Task<TrafficCountsViewModel> Read(TeamSpaceId teamSpaceId) =>
        await new ReadTrafficCountsUseCase(Volume, teamContracts, contractReader, Contributor.OfTheTeam).HandleAsync(new ReadTrafficCountsQuery(teamSpaceId), TestContext.Current.CancellationToken);

    private bool Silent(MicrocksReads reads) => silence is { } period && period.Covers(Clock.Now) && period.Reads == reads;

    private void ApplySilence()
    {
        if (Silent(MicrocksReads.Every))
        {
            sources.StopMicrocks();
        }
        if (Silent(MicrocksReads.Contracts))
        {
            sources.WithholdContracts();
        }
    }

    private async Task Project()
    {
        ApplySilence();
        await new KeepMicrocksReadingUseCase(microcks, lastReading).HandleAsync(new KeepMicrocksReadingCommand(PassId.New()), TestContext.Current.CancellationToken);
        sources.AnswerAgain();
        await Sum();
    }

    private Task Sum() => new SumTrafficCountsUseCase(Volume, new TeamTrafficRetention(new TeamSpaceTrafficSettings(Settings)), Volume, Clock).HandleAsync(new SumTrafficCountsCommand(PassId.New()), TestContext.Current.CancellationToken);

    /// <summary>The reads of Microcks a counting pass makes.</summary>
    internal enum MicrocksReads
    {
        Every,
        Contracts,
        Labels,
    }

    private sealed record Silence(DateTimeOffset From, DateTimeOffset Until, MicrocksReads Reads)
    {
        public bool Covers(DateTimeOffset at) => From <= at && at < Until;
    }

    /// <summary>The labels of the imports, read apart from the contracts: Microcks may answer one read and not the other.</summary>
    private sealed class MicrocksLabels(CountingFoundry foundry) : IMicrocksContractsGateway
    {
        public ValueTask<IReadOnlyList<ImportedApi>> ImportedApisAsync(CancellationToken cancellationToken) =>
            foundry.Silent(MicrocksReads.Labels)
                ? throw new MicrocksUnavailableException()
                : foundry.sources.ImportedApisAsync(cancellationToken);

        public ValueTask<IReadOnlyList<ImportedApi>> ServedApisAsync(CancellationToken cancellationToken) => foundry.sources.ServedApisAsync(cancellationToken);

        public ValueTask<ContractDocument?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) => foundry.sources.ContractOfAsync(api, cancellationToken);
    }

    /// <summary>The repositories of the teams, on a forge that may not answer.</summary>
    private sealed class Repositories(CountingFoundry foundry) : IRepositoryContractFilesGateway, IRepositoryContractsGateway
    {
        public ValueTask<RepositoryFiles?> FilesOnAsync(RepositoryBranch branch, CancellationToken cancellationToken)
        {
            foundry.ForgeReads++;
            return foundry.forgeSilence?.Covers(foundry.Clock.Now) == true
                ? throw new RepositoryUnavailableException(branch.Repository.Forge)
                : ((IRepositoryContractFilesGateway)foundry.sources).FilesOnAsync(branch, cancellationToken);
        }

        public ValueTask<ContractDocument?> ContractAtAsync(ContractLocation location, CancellationToken cancellationToken) =>
            ((IRepositoryContractsGateway)foundry.sources).ContractAtAsync(location, cancellationToken);
    }

    /// <summary>One start of a replica: its memory and its passes.</summary>
    private sealed class Replica
    {
        private readonly string name;
        private readonly CountObservedTrafficUseCase count;
        private readonly ForgetExpiredTrafficUseCase forget;

        public Replica(CountingFoundry foundry, string name)
        {
            this.name = name;
            Traffic = new ReplicaTraffic(foundry.Clock);
            var observed = new ObservedTrafficExchanges(new TrafficObservations(Traffic, foundry.Settings, foundry.Clock));
            count = new CountObservedTrafficUseCase(
                foundry.Divergences(observed),
                observed,
                foundry.Volume,
                foundry.Clock);
            forget = new ForgetExpiredTrafficUseCase(foundry.Settings, Traffic, foundry.Clock);
        }

        public ReplicaTraffic Traffic { get; }

        public IReadOnlyCollection<TeamSpaceId> Waiting => count.WaitingSpaces;

        public async Task Count() => await count.HandleAsync(new CountObservedTrafficCommand(name, PassId.New()), TestContext.Current.CancellationToken);

        public async Task CountThenForget()
        {
            await Count();
            await forget.ForgetAsync(TestContext.Current.CancellationToken);
        }
    }

    /// <summary>A team without <c>.foundry/mappings.yaml</c>.</summary>
    private sealed class NoTrafficMappings : ITeamTrafficMappingsGateway
    {
        public ValueTask<TrafficMappings> TrafficAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult<TrafficMappings>(new([]));
    }
}
