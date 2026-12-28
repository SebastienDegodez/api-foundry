// Bindings of postgresql-state-storage.feature. S1: the replicas of an instance in postgresql mode, each its own
// composition of the use cases (AcceptProposedContractUseCase, ListProposedContractsUseCase) over the same internal
// gateways, in memory here (the proposed contracts and the decision journal), standing for the database they share; the
// decision clock is fixed by the step. S3: one start of Foundry builds the repositories and gateways of the state from its
// settings, as the composition root does (StateStorageModule.AddStateStorageModule), then the use cases over them, and
// serves the list of the proposed contracts and the decision journal. No PostgreSQL here: the walking skeleton of S1 and
// the scenarios that need a real database are the integration tests of Foundry.IntegrationTest/StateStorage. A label of
// the team space is rendered with the product's French labels (MessageBundle). Scenario names start with their number
// (S1_, S3_).
using Foundry.UnitTest.Authorization;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;
using Foundry.Infrastructure.Messages;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.DecisionJournal;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Reqnroll;

namespace Foundry.UnitTest.StateStorage;

[Binding]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class PostgresqlStateStorageSteps : IDisposable
{
    private const string Date = @"(\d{4}-\d{2}-\d{2})";
    private const string Time = @"(\d{2}:\d{2})";

    /// <summary>The setting a start in postgresql mode requires: the file of the connection Secret.</summary>
    private const string ConnectionPathSetting = "foundry.storage.postgresql.connection-path";

    private static readonly MessageBundle French = MessageBundle.For(Language.French);

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-postgresql-state-storage-").FullName;
    private readonly InMemoryProposedContracts sharedContracts = new();
    private readonly InMemoryDecisionJournal sharedJournal = new();
    private readonly FixedDecisionClock decisionClock = new();
    private readonly Dictionary<string, Replica> replicas = [];

    private TeamSpaceId team = new("payments-team");
    private string? proposedContractId;
    private ProposedContractSummary? shown;
    private Dictionary<string, string?> settings = [];
    private Exception? refused;

    [Given(@"^une instance de Foundry en mode de stockage « (postgresql) » avec (\d+) répliques$")]
    public void AnInstanceWithReplicas(string mode, int count)
    {
        Assert.Equal("postgresql", mode);
        foreach (var name in Enumerable.Range(0, count).Select(index => ((char)('A' + index)).ToString()))
        {
            replicas[name] = new Replica(
                new AcceptProposedContractUseCase(sharedContracts, sharedJournal, decisionClock, Contributor.OfTheTeam),
                new ListProposedContractsUseCase(sharedContracts, Contributor.OfTheTeam));
        }
    }

    [Given(@"^une proposition de ([a-z-]+), le contrat proposé le " + Date + " à " + Time + " depuis le trafic de ([a-z-]+), acceptée par Inès le "
        + Date + " à " + Time + " sur la réplique ([A-Z])$")]
    public async Task AProposalAcceptedOnReplica(string teamSpace, string proposedDate, string proposedTime, string flowName, string date, string time, string replica)
    {
        team = new TeamSpaceId(teamSpace);
        proposedContractId = await Propose(flowName, At(proposedDate, proposedTime));
        decisionClock.Set(At(date, time));
        await replicas[replica].Accept.HandleAsync(new AcceptProposedContractCommand(team, new ProposedContractId(proposedContractId), new Reviewer("Inès")),
            TestContext.Current.CancellationToken);
    }

    [When(@"^Inès ouvre son espace d'équipe sur la réplique ([A-Z])$")]
    public async Task InesOpensHerTeamSpaceOn(string replica) =>
        shown = (await replicas[replica].List.HandleAsync(new ListProposedContractsQuery(team), TestContext.Current.CancellationToken)).Contracts
            .SingleOrDefault(contract => contract.Id == proposedContractId);

    [Then(@"^la proposition est « ([^»]+) »$")]
    public void TheProposalIs(string label) => Assert.Equal(label, shown is null ? "(no proposed contract " + proposedContractId + " shown)" : Label(shown));

    [Given(@"^une instance de Foundry dont le mode de stockage est « (postgresql) », sans secret de connexion$")]
    public void AnInstanceWithoutConnectionSecret(string mode) => settings = new()
    {
        ["foundry:storage:mode"] = mode,
        ["foundry:decisions:directory"] = Path.Combine(folder, "decisions"),
        ["foundry:team-spaces:directory"] = Path.Combine(folder, "team-spaces"),
    };

    [When(@"^Foundry démarre en mode postgresql$")]
    public async Task FoundryStarts() => refused = await Record.ExceptionAsync(StartAndServe);

    [Then(@"^il refuse de démarrer en nommant le réglage du chemin du secret de connexion$")]
    public void TheStartIsRefusedNamingTheConnectionPath() =>
        Assert.Contains(ConnectionPathSetting, refused?.Message ?? "(Foundry started without refusing)", StringComparison.Ordinal);

    public void Dispose() => Directory.Delete(folder, recursive: true);

    /// <summary>
    /// One start of Foundry: the repositories and gateways of its settings, the use cases over them, then the list of the
    /// proposed contracts and the decision journal of the team space served once.
    /// </summary>
    private async Task StartAndServe()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        await using var provider = new ServiceCollection().AddSingleton(TimeProvider.System).AddStateStorageModule(configuration).BuildServiceProvider();
        var proposedContracts = provider.GetRequiredService<IProposedContractRepository>();
        await new ListProposedContractsUseCase(proposedContracts, Contributor.OfTheTeam).HandleAsync(new ListProposedContractsQuery(team), TestContext.Current.CancellationToken);
        await new ListDecisionsUseCase(provider.GetRequiredService<IDecisionJournalGateway>(), provider.GetRequiredService<IProposalRepository>(), Contributor.OfTheTeam)
            .HandleAsync(ListDecisionsQuery.Of(team), TestContext.Current.CancellationToken);
    }

    /// <summary>The contract proposed from the traffic of that flow at that time, kept: its id is the digest of its document.</summary>
    private async Task<string> Propose(string flowName, DateTimeOffset proposedAt)
    {
        var document = "openapi: 3.0.3\ninfo: {title: " + flowName + ", version: 1.0.0}\npaths:\n  /webhooks/settlements:\n    post: {}\n";
        var id = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(document)));
        var content = new ProposedContractContent(
            new ProposedFlow(new TrafficFlowName(flowName), new ItemName(flowName + ".openapi.yaml")),
            new ContractStructure(new ProposedOperations([new ProposedOperation(
                new OperationRoute(new RouteMethod("POST"), new RoutePath("/webhooks/settlements")),
                new OperationEvidence(new CallsSeen(12), new ProposedFields([])))]), new DocumentText(document)));
        await sharedContracts.SaveAsync(ProposedContract.Propose(new ProposedContractId(id), team, content, proposedAt), TestContext.Current.CancellationToken);
        return id;
    }

    private static string Label(ProposedContractSummary listed) => listed.State switch
    {
        Decision.Accepted => French.Required("ui.overview.proposedContracts.acceptedBy", listed.DecidedBy!, Day(listed.DecidedAt!.Value), Hour(listed.DecidedAt.Value)),
        Decision.Rejected => French.Required("ui.overview.proposedContracts.rejectedBy", listed.DecidedBy!, Day(listed.DecidedAt!.Value), Hour(listed.DecidedAt.Value)),
        _ => French.Required("ui.overview.proposedContracts.pending"),
    };

    private static DateTimeOffset At(string date, string time) =>
        DateTimeOffset.Parse(date + "T" + time + ":00Z", CultureInfo.InvariantCulture);

    private static string Day(DateTimeOffset instant) => instant.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string Hour(DateTimeOffset instant) => instant.UtcDateTime.ToString("HH:mm", CultureInfo.InvariantCulture);

    /// <summary>The use cases of one replica, composed over the gateways every replica shares.</summary>
    private sealed record Replica(AcceptProposedContractUseCase Accept, ListProposedContractsUseCase List);

    /// <summary>In-memory proposed contracts of the acceptance tests (internal gateway, in-memory by policy), shared by the replicas.</summary>
    private sealed class InMemoryProposedContracts : IProposedContractRepository
    {
        private readonly List<ProposedContract> kept = [];

        public ValueTask<ProposedContract?> FindAsync(ProposedContractId id, TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(kept.FirstOrDefault(contract => contract.IsIdentifiedBy(id, teamSpaceId)));

        public ValueTask SaveAsync(ProposedContract contract, CancellationToken cancellationToken)
        {
            var index = kept.FindIndex(contract.SharesIdentityWith);
            if (index < 0)
            {
                kept.Add(contract);
            }
            else
            {
                kept[index] = contract;
            }

            return ValueTask.CompletedTask;
        }

        public ValueTask<IReadOnlyList<ProposedContract>> AllInAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<ProposedContract>>(kept.Where(contract => contract.BelongsTo(teamSpaceId)).ToList());
    }
}
