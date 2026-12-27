// Bindings of contribution.feature, at the use-case level: a pass writes the catalogue, reads the delivered examples
// (ProjectApiExamplesUseCase, the journal of the deliveries in memory), then the operations and what Microcks imported
// (ProjectApiOperationsUseCase, the real parser and the real store of files), each step stopped by the failure of the one before
// as in the host, then scores the contracts; a person reads the contribution (ReadContributionUseCase) through what the
// catalogue publishes.
using System.Globalization;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Application.ContractScores;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.ContractScores;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;
using Foundry.UnitTest.DeliveredExamples;
using Reqnroll;

namespace Foundry.UnitTest.ContractScores;

[Binding]
[Scope(Tag = "contribution")]
public sealed class ContributionSteps : IDisposable
{
    private const string TeamRule = "la règle d'équipe";
    private const string NoOperation = "openapi: 3.0.3\ninfo: { title: Claims API, version: '1.0' }\npaths: {}\n";

    private static readonly TeamSpaceId ClaimsTeam = new("claims-team");
    private static readonly DateTimeOffset MergedAt = new(2026, 12, 26, 9, 0, 0, TimeSpan.Zero);
    private static readonly string[] Operations = ["POST /claims", "GET /claims/{claimId}", "POST /claims/{claimId}/close"];
    private static readonly string Contract = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ContractScores", "reference", "claims-api-1.0.yaml"));

    private readonly DirectoryInfo shared = Directory.CreateTempSubdirectory("foundry-contribution-");
    private readonly CatalogueSources sources = new();
    private readonly InMemoryDeliveredExamplesJournal journal = new();
    private readonly Imported microcks = new();
    private readonly FileApiOperationsStore operations;
    private readonly FileScoreStore scores;
    private CatalogueEntry entry = Entry("1.0", ApiProtocol.Rest, ApiOwner.Of([ClaimsTeam]));
    private bool journalUnreadable;
    private int pullRequest;
    private ContributionViewModel? read;
    private Exception? refusal;

    public ContributionSteps()
    {
        operations = new FileApiOperationsStore(shared.FullName);
        scores = new FileScoreStore(shared.FullName);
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
    public void Examples(Table examples)
    {
        foreach (var row in examples.Rows)
        {
            Propose(row["exemple"], row["opération"], row["accepté par"], merged: row["livré"] == "oui");
            if (row["importé"] == "oui")
            {
                microcks.Import(row["opération"], row["exemple"]);
            }
        }
    }

    [Given(@"^l'exemple (\S+) de (.+) livré de nouveau, accepté par la règle d'équipe$")]
    public void DeliveredAgain(string example, string operation) => Propose(example, operation, TeamRule, merged: true);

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

    [Given("^le journal des exemples livrés est illisible$")]
    public void TheJournalIsUnreadable() => journalUnreadable = true;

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
    public async Task APass()
    {
        var at = new DateTimeOffset(2026, 12, 27, 10, 0, 0, TimeSpan.Zero);
        await sources.WriteAsync(InternalCatalogue.Of([entry], at).WithExamplesOf(await sources.ReadAsync(Stop)), Stop);
        await Record.ExceptionAsync(ReadTheExamplesThenTheOperations);
        await new ScoreContractsUseCase(new CatalogueScorableContracts(new KeptContracts(sources, operations)), new OpenApiContractReadings(), scores, new InstanceClock { Now = at })
            .HandleAsync(new ScoreContractsCommand(PassId.New()), Stop);
    }

    [When(@"^\S+, de (\S+), lit l'apport de (.+)$")]
    public async Task SomeoneReads(string team, string api) => read = await ReadAsync(api, SignedInUser.MemberOf(team));

    [When("^un partenaire lit l'apport de (.+)$")]
    public async Task APartnerReads(string api) => refusal = await Record.ExceptionAsync(() => ReadAsync(api, PartnerUser.Of("acme-retail")));

    [Then(@"^elle lit « Avec Foundry et Microcks : \+(\d+) »$")]
    public void TheTotal(int earned) => Assert.Equal((earned, 25), (Read.Earned, Read.Possible));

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
        var score = (await scores.OfAsync(entry.Api.Identity.Name, Stop))!.Score;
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
        var seen = new VisibleKeptCatalogue(sources, new FileVisibilityJournal(shared.FullName));
        return new ReadContributionUseCase(new CatalogueApisInUse(new ApiCoverages(seen, operations)), new CatalogueScoreReaders(new ApiReaders(seen)), person)
            .HandleAsync(new ReadContributionQuery(new ApiName(api)), Stop);
    }

    private async Task ReadTheExamplesThenTheOperations()
    {
        IDeliveredExamplesJournalGateway deliveries = journalUnreadable ? new UnreadableJournal() : journal;
        await new ProjectApiExamplesUseCase(sources, new ProposalMergedExamples(new MergedExampleList(deliveries, new InMemoryMicrocksReadings())))
            .HandleAsync(new ProjectApiExamplesCommand(PassId.New()), Stop);
        var contracts = new PublishedContractTexts(new ImportedContractTextsOfDesign(sources), new ContractOperationsDescriptions(new YamlContractDescriptions()), NoEventOperations.Instance);
        await new ProjectApiOperationsUseCase(sources, contracts, operations, sources, microcks).HandleAsync(new ProjectApiOperationsCommand(PassId.New()), Stop);
    }

    private void Hold(string version, string text) => sources.Hold(ApiIdentity.Of("Claims API", version), new ContractDocument("claims-api.yaml", text));

    /// <summary>The example, accepted so, in a pull request of its own, merged or still open.</summary>
    private void Propose(string example, string operation, string acceptedBy, bool merged)
    {
        var acceptance = acceptedBy == TeamRule ? ExampleAcceptance.TeamRule : new ExampleAcceptance(new Reviewer(acceptedBy), MergedAt.AddHours(-2));
        var number = (++pullRequest).ToString(CultureInfo.InvariantCulture);
        var address = new Uri("https://github.com/claims/claims-api/pull/" + number);
        journal.Record(ClaimsTeam, new ExamplePullRequestOpened(
            new DeliveredExample(
                new ExampleSubject(ApiIdentity.Of("Claims API", "1.0"), new ReviewItemKey(new OperationKey(operation), new ItemName(example))),
                new ExampleReview(new ExampleProduction("nominal", new ValueOrigins([OriginKind.Dictionary])), acceptance)),
            new PullRequestOpening(
                new PullRequestLocation(new PullRequestBranches(RepositoryBranch.Of(Forge.GitHub, "claims/claims-api", "main"), new BranchName("foundry/proposal-" + number)),
                    address, new PullRequestPin(number, new MergeCommit("c0ffee" + number))),
                MergedAt.AddHours(-1))));
        if (merged)
        {
            journal.Settle(ClaimsTeam, new PullRequestSettled(new PullRequestAddress(address.OriginalString),
                new PullRequestSettlement(Domain.Proposal.PullRequestState.Merged, MergedAt.AddMinutes(pullRequest))));
        }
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

    /// <summary>A journal of the deliveries that cannot be read.</summary>
    private sealed class UnreadableJournal : IDeliveredExamplesJournalGateway
    {
        public ValueTask RecordAsync(TeamSpaceId teamSpaceId, ExamplePullRequestOpened opened, CancellationToken cancellationToken) => throw new IOException("unreadable");

        public ValueTask<bool> SettleAsync(TeamSpaceId teamSpaceId, PullRequestSettled settled, CancellationToken cancellationToken) => throw new IOException("unreadable");

        public ValueTask<ExampleDeliveries> JournalAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => throw new IOException("unreadable");

        public ValueTask<IReadOnlyList<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken) => throw new IOException("unreadable");
    }
}
