// Bindings of contribution.feature and, with ContributionFollowedSteps.cs, of contribution-followed.feature, at the use-case level: a pass writes the catalogue, reads the delivered examples
// (ProjectApiExamplesUseCase, the real journal of the deliveries, of files), then the operations and what Microcks imported
// (ProjectApiOperationsUseCase, the real parser and the real store of files), each step stopped by the failure of the one before
// as in the host, then scores the contracts; a person reads the contribution (ReadContributionUseCase) through what the
// catalogue publishes, the owner told by the team spaces at that moment (CatalogueOwnedNow).
using System.Globalization;
using Foundry.Application.Access;
using Foundry.Application.Catalogue;
using Foundry.Application.ClientGeneration;
using Foundry.Application.ContractAudits;
using Foundry.Application.ContractScores;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Shared;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.ContractScores;
using Foundry.Infrastructure.ContractScores.Contract;
using Foundry.Infrastructure.ContractScores.Contributions;
using Foundry.Infrastructure.Proposal;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.AgentCards;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;
using Foundry.UnitTest.DeliveredExamples;
using Reqnroll;

namespace Foundry.UnitTest.ContractScores;

[Binding]
[Scope(Tag = "contribution")]
public sealed partial class ContributionSteps : IDisposable
{
    private const string TeamRule = "la règle d'équipe";
    private const string NoOperation = "openapi: 3.0.3\ninfo: { title: Claims API, version: '1.0' }\npaths: {}\n";

    private static readonly TeamSpaceId ClaimsTeam = new("claims-team");
    private static readonly DateTimeOffset MergedAt = new(2026, 12, 26, 9, 0, 0, TimeSpan.Zero);
    private static readonly string[] Operations = ["POST /claims", "GET /claims/{claimId}", "POST /claims/{claimId}/close"];
    private static readonly string Contract = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ContractScores", "reference", "claims-api-1.0.yaml"));

    private readonly DirectoryInfo shared = Directory.CreateTempSubdirectory("foundry-contribution-");
    private readonly CatalogueSources sources = new();
    private readonly Owners owners = new();
    private readonly Imported microcks = new();
    private readonly FileApiOperationsStore operations;
    private readonly ScoreStore scores;
    private readonly FileDeliveredExamplesJournal journal;
    private readonly FileSdkRepositories sdks;
    private readonly PipelineTrustJournal pipelines;
    private CatalogueEntry entry = Entry("1.0", ApiProtocol.Rest, ApiOwner.Of([ClaimsTeam]));
    private bool journalOutOfReach;
    private int pullRequest;
    private ContributionViewModel? read;
    private Exception? refusal;

    public ContributionSteps()
    {
        operations = new FileApiOperationsStore(shared.FullName);
        scores = new ScoreStore(new ApiDocumentFiles(shared.FullName, ScoreStore.Folder));
        sdks = new FileSdkRepositories(shared.FullName, _ => { });
        pipelines = new PipelineTrustJournal(new FilePipelineTrustLines(shared.FullName), _ => { });
        journal = new FileDeliveredExamplesJournal(shared.FullName, _ => { });
    }

    public void Dispose() => shared.Delete(recursive: true);

    [Given("^Claims API 1\\.0, de claims-team, aux trois opérations declareClaim, getClaim et closeClaim$")]
    [Given("^le contrat de Claims API 1\\.0 retrouve ses trois opérations$")]
    public void TheContract() => Hold("1.0", Contract);

    [Given("^le contrat de Claims API 1\\.0 n'a plus aucune opération$")]
    public void NoOperationLeft() => Hold("1.0", NoOperation);

    [Given(@"^Claims API passe en version (\S+)$")]
    public void ANewVersion(string version)
    {
        entry = Entry(version, ApiProtocol.Rest, ApiOwner.Of([ClaimsTeam]));
        Hold(version, Contract);
    }

    [Given("^ces exemples de Claims API 1\\.0 :$")]
    public async Task Examples(Table examples)
    {
        foreach (var row in examples.Rows)
        {
            await ProposeAsync(row["exemple"], row["opération"], row["accepté par"], merged: row["livré"] == "oui");
            if (row["importé"] == "oui")
            {
                microcks.Import(row["opération"], row["exemple"]);
            }
        }
    }

    [Given(@"^l'exemple (\S+) de (.+) livré de nouveau, accepté par la règle d'équipe$")]
    public Task DeliveredAgain(string example, string operation) => ProposeAsync(example, operation, TeamRule, merged: true);

    [Given("^Microcks a importé un exemple de chaque opération de Claims API 1\\.0, que Foundry n'a pas livré$")]
    public void ImportedFromElsewhere()
    {
        foreach (var operation in Operations)
        {
            microcks.Import(operation, "du-contrat");
        }
    }

    [Given("^Microcks ne donne plus ses exemples$")]
    public void MicrocksStops() => microcks.Stopped = true;

    [Given("^le journal des exemples livrés est inaccessible$")]
    public void TheJournalIsOutOfReach() => journalOutOfReach = true;

    [Given("^les lignes du journal des exemples livrés sont tronquées$")]
    public async Task TheLinesAreTorn()
    {
        // The journal of another team, read after it, is whole: it does not hide the damage.
        await journal.SettleAsync(new TeamSpaceId("payments-team"), new PullRequestSettled(new PullRequestAddress("https://github.com/acme/payments/pull/1"),
            new PullRequestSettlement(Domain.Proposal.PullRequestState.Merged, MergedAt)), Stop);
        Tear(from: 0);
    }

    [Given("^la dernière ligne du journal des exemples livrés est tronquée$")]
    public void TheLastLineIsTorn() => Tear(from: File.ReadAllLines(JournalFile).Length - 1);

    [Given("^les équipes propriétaires ne se lisent plus$")]
    public void TheOwnersAreUnreadable() => owners.Unreadable = true;

    [Given("^Foundry ne sait plus à qui est Claims API$")]
    public void UnknownOwner() => entry = Entry("1.0", ApiProtocol.Rest, ApiOwner.Unknown());

    [Given("^Claims API n'a plus d'équipe$")]
    public void NoOwner() => entry = Entry("1.0", ApiProtocol.Rest, ApiOwner.Common());

    [Given("^Claims API devient une API d'événements$")]
    public async Task AnEventsApi()
    {
        await APass();
        entry = Entry("1.0", ApiProtocol.Events, ApiOwner.Of([ClaimsTeam]));
    }

    [Given("^Claims API n'a qu'un contrat proposé$")]
    public async Task OnlyProposed()
    {
        await APass();
        entry = CatalogueEntry.WithoutContract(entry.Api, ApiOwner.Of([ClaimsTeam]),
            new ContractProposal(new Domain.Catalogue.ProposalReview(ProposalReviewState.InReview, new ReviewDates(DateTimeOffset.UnixEpoch, null)), new ProposedShape([])));
    }

    [Given("^claims-team rend Claims API privée$")]
    public async Task MadePrivate()
    {
        await APass();
        await new ChooseApiVisibilityUseCase(sources, new FileVisibilityJournal(shared.FullName), new InstanceClock(), SignedInUser.ManagerOf("claims-team")).HandleAsync(
            new ChooseApiVisibilityCommand(new VisibilityDecisionId(Guid.NewGuid()), entry.Api.Identity.Name, ApiVisibility.Private, "Lina"), Stop);
    }

    [Given("^une passe du catalogue$")]
    public Task APass() => PassOverAsync(entry);

    [Given("^une passe où Microcks ne sert plus Claims API$")]
    public Task APassWithoutTheApi() => PassOverAsync();

    private async Task PassOverAsync(params CatalogueEntry[] served)
    {
        var (at, last) = (new DateTimeOffset(2026, 12, 27, 10, 0, 0, TimeSpan.Zero), await sources.ReadAsync(Stop));
        comparisons = VersionComparisons.KeptOf(compared, comparisons);
        await sources.WriteAsync(InternalCatalogue.Of(CatalogueEntries.MostRecentOf(served.Select(one => one.ObservedAs(traffic))), new CataloguePass(at, comparisons)).WithExamplesOf(last).RememberingInForce(last), Stop);
        // The host logs what stops a pass and goes on: here, nothing may but the journal the scenario put out of reach.
        Assert.Equal(journalOutOfReach, await Record.ExceptionAsync(ReadTheExamplesThenTheOperations) is { } stopped && Assert.IsType<IOException>(stopped) is not null);
        var (contracts, tasks, clock) = (new CatalogueScorableContracts(new KeptContracts(sources, operations), new AgentCardStates(NoAgentCards.Instance)),
            new ScoringTaskStore(new ApiDocumentFiles(shared.FullName, ScoringTaskStore.Folder)), new InstanceClock { Now = at });
        await new PlanScoringsUseCase(contracts, tasks, scores, clock).HandleAsync(new PlanScoringsCommand(PassId.New()), Stop);
        await new RunScoringsUseCase(contracts, tasks, new OpenApiContractReadings(new ContractExpectationsReads(ContractAuditsModule.Outlines())), scores, clock)
            .HandleAsync(new RunScoringsCommand(PassId.New()), Stop);
    }

    [When(@"^\S+, de (\S+), lit l'apport de (.+)$")]
    public async Task SomeoneReads(string team, string api) => read = await ReadAsync(api, SignedInUser.MemberOf(team));

    [When("^un partenaire lit l'apport de (.+)$")]
    public async Task APartnerReads(string api) => refusal = await Record.ExceptionAsync(() => ReadAsync(api, PartnerUser.Of("acme-retail")));

    [Then(@"^elle lit « Avec Foundry et Microcks : \+(\d+) »$")]
    public void TheTotal(int earned) => Assert.Equal(earned, Read.Earned);

    [Then("^elle ne lit les points d'aucun besoin$")]
    public void NoNeed() => Assert.Null(Read.Needs);

    [Then("^elle lit les points de chaque besoin :$")]
    public void TheNeeds(Table expected)
    {
        var needs = Assert.IsType<IReadOnlyList<NeedPointsViewModel>>(Read.Needs, exactMatch: false);
        Assert.Equal(expected.Rows.Select(row => (row["besoin"], row["points"])), needs.Select(need => (need.Need, $"{need.Earned} / {need.Possible}")));
        Assert.Equal((needs.Sum(need => need.Earned), needs.Sum(need => need.Possible)), (Read.Earned, Read.Possible));
    }

    [Then(@"^la note du contrat est « Agents : (\d+) / (\d+) » et « Humains : (\d+) / (\d+) »$")]
    public async Task TheScore(int agents, int agentsPossible, int humans, int humansPossible)
    {
        var score = (await scores.OfAsync(entry.Api.Identity.Name, Stop))!.Last.Appraisal.Score;
        Assert.Equal((agents, agentsPossible, humans, humansPossible),
            (score.Agents.Total().Earned, score.Agents.Total().Possible, score.Humans.Total().Earned, score.Humans.Total().Possible));
    }

    [Then("^elle ne lit aucun apport$")]
    public void Nothing() => Assert.Null(read);

    [Then("^la lecture de l'apport lui est refusée$")]
    public void Refused() => Assert.IsType<NotAnInternalUserException>(refusal);

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private ContributionViewModel Read => read ?? throw new InvalidOperationException("No contribution was read.");

    private Task<ContributionViewModel?> ReadAsync(string api, IUserAuthorization person)
    {
        var seen = new VisibleKeptCatalogue(new CatalogueOwnedNow(sources, owners), new FileVisibilityJournal(shared.FullName));
        return new ReadContributionUseCase(new CatalogueApisInUse(new ApiCoverages(seen, operations), new SdkLinks(sdks, new AccessSdkPipelineRevocations(new RevokedSdkPipelines(pipelines)))), new ContributionStore(new ApiDocumentFiles(shared.FullName, ContributionStore.Folder)), new CatalogueScoreReaders(new ApiReaders(seen)), person)
            .HandleAsync(new ReadContributionQuery(new ApiName(api)), Stop);
    }

    private async Task ReadTheExamplesThenTheOperations()
    {
        IDeliveredExamplesJournalGateway deliveries = journalOutOfReach ? new JournalOutOfReach() : journal;
        await new ProjectApiExamplesUseCase(sources, new ProposalMergedExamples(new MergedExampleList(deliveries, new InMemoryMicrocksReadings())))
            .HandleAsync(new ProjectApiExamplesCommand(PassId.New()), Stop);
        var contracts = new PublishedContractTexts(new ImportedContractTextsOfDesign(sources), new ContractOperationsDescriptions(new YamlContractDescriptions()), NoEventOperations.Instance);
        await new ProjectApiOperationsUseCase(sources, contracts, operations, sources, microcks).HandleAsync(new ProjectApiOperationsCommand(PassId.New()), Stop);
    }

    private void Hold(string version, string text) => sources.Hold(ApiIdentity.Of("Claims API", version), new ContractDocument("claims-api.yaml", text));

    /// <summary>The example, accepted so, in a pull request of its own, merged or still open.</summary>
    private async Task ProposeAsync(string example, string operation, string acceptedBy, bool merged)
    {
        var acceptance = acceptedBy == TeamRule ? ExampleAcceptance.TeamRule : new ExampleAcceptance(new Reviewer(acceptedBy), MergedAt.AddHours(-2));
        var number = (++pullRequest).ToString(CultureInfo.InvariantCulture);
        var address = new Uri("https://github.com/claims/claims-api/pull/" + number);
        await journal.RecordAsync(ClaimsTeam, new ExamplePullRequestOpened(
            new DeliveredExample(
                new ExampleSubject(ApiIdentity.Of("Claims API", "1.0"), new ReviewItemKey(new OperationKey(operation), new ItemName(example))),
                new ExampleReview(new ExampleProduction("nominal", new ValueOrigins([OriginKind.Dictionary])), acceptance)),
            new PullRequestOpening(
                new PullRequestLocation(new PullRequestBranches(RepositoryBranch.Of(Forge.GitHub, "claims/claims-api", "main"), new BranchName("foundry/proposal-" + number)),
                    address, new PullRequestPin(number, new MergeCommit("c0ffee" + number))),
                MergedAt.AddHours(-1))), Stop);
        if (merged)
        {
            await journal.SettleAsync(ClaimsTeam, new PullRequestSettled(new PullRequestAddress(address.OriginalString),
                new PullRequestSettlement(Domain.Proposal.PullRequestState.Merged, MergedAt.AddMinutes(pullRequest))), Stop);
        }
    }

    private string JournalFile => Path.Combine(shared.FullName, ClaimsTeam.Value, "delivered-examples.jsonl");

    /// <summary>The lines of the journal from this one on, each cut in its middle as a crash would; one torn line when it holds none.</summary>
    private void Tear(int from)
    {
        var lines = File.Exists(JournalFile) ? File.ReadAllLines(JournalFile) : ["{torn}"];
        Directory.CreateDirectory(Path.GetDirectoryName(JournalFile)!);
        File.WriteAllLines(JournalFile, lines.Select((line, index) => index < from ? line : line[..(line.Length / 2)]));
    }

    private static CatalogueEntry Entry(string version, ApiProtocol protocol, ApiOwner owner) =>
        new(new ServedApi(ApiIdentity.Of("Claims API", version), protocol), new ApiImport(owner, new ImportDate(null)));

    /// <summary>The examples Microcks imported for Claims API 1.0, until it stops giving them.</summary>
    private sealed class Imported : IExampleRequestsGateway
    {
        private readonly List<ImportedExampleRequest> requests = [];

        public bool Stopped { get; set; }

        public void Import(string operation, string example) =>
            requests.Add(new ImportedExampleRequest(operation, example, operation.Split(' ')[0], "/claims", string.Empty, new Dictionary<string, string>(), string.Empty));

        public ValueTask<IReadOnlyList<ImportedExampleRequest>> RequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken) => Stopped
            ? throw new CatalogueMicrocksUnavailableException(new InvalidOperationException("stopped"))
            : ValueTask.FromResult<IReadOnlyList<ImportedExampleRequest>>(api.Version.Value == "1.0" ? [.. requests] : []);
    }

    /// <summary>What the team spaces tell of the owners: nothing the pass did not, until it cannot be read.</summary>
    private sealed class Owners : ITeamSpaceRepositoryOwners
    {
        public bool Unreadable { get; set; }

        public ValueTask<ApiOwner> OwnerOfAsync(RepositoryName? repository, CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<IReadOnlyDictionary<RepositoryName, ApiOwner>> OwnersOfAsync(IReadOnlyCollection<RepositoryName> repositories, CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyDictionary<RepositoryName, ApiOwner>>(new Dictionary<RepositoryName, ApiOwner>());

        public ValueTask<AssignedApis> AssignedAsync(CancellationToken cancellationToken) =>
            Unreadable ? throw new ApiAssignmentsUnreadableException(new IOException("unreadable")) : ValueTask.FromResult(AssignedApis.None);
    }

    /// <summary>A journal of the deliveries whose file or database does not open.</summary>
    private sealed class JournalOutOfReach : IDeliveredExamplesJournalGateway
    {
        public ValueTask RecordAsync(TeamSpaceId teamSpaceId, ExamplePullRequestOpened opened, CancellationToken cancellationToken) => throw new IOException("out of reach");

        public ValueTask<bool> SettleAsync(TeamSpaceId teamSpaceId, PullRequestSettled settled, CancellationToken cancellationToken) => throw new IOException("out of reach");

        public ValueTask<ExampleDeliveries> JournalAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => throw new IOException("out of reach");

        public ValueTask<IReadOnlyList<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken) => throw new IOException("out of reach");
    }
}
