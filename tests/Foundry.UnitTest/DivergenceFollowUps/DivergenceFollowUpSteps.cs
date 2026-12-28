using Foundry.UnitTest.Authorization;
using Foundry.Application.Design.Published;
using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.Proposals;
using Foundry.UnitTest.Proposal;
using Foundry.UnitTest.TeamSpace;
// Bindings of divergence-follow-up.feature: the scenarios enter through Test design's DecideDivergenceUseCase,
// ListDivergenceFollowUpsUseCase and ProposeMicrocksTestUseCase, and through Proposal and decision's
// PreviewContractUpdateUseCase and OpenContractUpdatePullRequestUseCase, wired as the composition root wires them to the
// field divergences (TrafficDesignSourceReader, the listing of FieldDivergenceLists), Contract governance's
// ContractUpdateAnswers (through Test design's ContractDeparturesOfDesign) and the published queries of
// Traffic observation and Team context. The traffic
// is the in-memory DivergenceTraffic of the field divergences; the repository, the administrator's bindings, the YAML editor
// and the forge are the in-memory CorrectionSources of the contract correction, the editor answering the revised text a
// scenario registers and recording the edits it is given; the divergence decisions are kept by the real
// FileDivergenceDecisionJournal, in a folder of the scenario's own deleted after it, and read back through it; their clock,
// the team settings and Microcks are the FollowUpDoubles. The real YAML patch is proven by the infrastructure tests.
using Foundry.Application.TeamSpace;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Traffic;
using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Design;
using Foundry.UnitTest.ContractCorrection;
using Foundry.UnitTest.ContractTrafficCoverage;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.DeliveryPreview;
using Foundry.UnitTest.FieldDivergences;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TeamContext;
using Reqnroll;
using static Foundry.UnitTest.FieldDivergences.DivergenceTraffic;
using ContractReferences = Foundry.Domain.Contract.ContractReferences;

namespace Foundry.UnitTest.DivergenceFollowUps;

[Binding]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class DivergenceFollowUpSteps : IDisposable
{
    private const string File = "openapi.yaml";
    private const string Contract = "the OpenAPI of Order API 1.3";
    private const string Updated = "the OpenAPI of Order API 1.3\nwith what its traffic shows";
    private const string Customer = "\"customer\":{\"id\":\"C-1042\",\"email\":\"lea.durand@example.com\"}";
    private const string WithoutEmail = "\"customer\":{\"id\":\"C-1042\"}";
    private const string Status = "status";
    private const string Body = "body";
    private const string Separator = " · ";

    private static readonly TeamSpaceId PaymentsTeam = new("payments-team");
    private static readonly TeamSpaceId ShopTeam = new("shop-team");
    private static readonly RepositoryName OrderRepository = new(Forge.GitHub, "payments/order-api");
    private static readonly ContractLocation Location = ContractLocation.Of(Forge.GitHub, OrderRepository.Value, "main", File);
    private static readonly ApiIdentity OrderApi = OrderContracts.OrderApiIdentity;
    private static readonly Decider Ines = new("ines");
    private static readonly Decider Karim = new("karim");
    private static readonly Decider Lucas = new("lucas");
    private static readonly string LongStatus = "SHIPPED-" + string.Concat(Enumerable.Repeat("NORTH-", 12));
    private static readonly Dictionary<string, string> NoHeader = [];

    private readonly CorrectionSources sources = new();
    private readonly FollowUpDoubles doubles = new();
    private readonly InMemoryContractReader contractReader = new();
    private readonly DivergenceTraffic traffic = new();
    private readonly InMemoryContractChangeJournal contractChanges = new();
    private readonly string directory = Directory.CreateTempSubdirectory("foundry-divergence-follow-up-").FullName;
    private readonly List<string> skipped = [];
    private readonly FileDivergenceDecisionJournal journal;
    private DivergenceDecisionsBound bound = DivergenceDecisionsBound.Default;
    private DecideDivergenceUseCase decide;
    private ListDivergenceFollowUpsUseCase followUps;
    private ReadDivergenceFollowUpUseCase readFollowUp;
    private ProposeMicrocksTestUseCase proposeTest;
    private PreviewContractUpdateUseCase preview;
    private OpenContractUpdatePullRequestUseCase openPullRequest;
    private RetrieveOpenedContractUpdateUseCase retrieveOpened;

    private DivergenceFollowUpsViewModel? listed;
    private FollowUpViewModel? decided;
    private MicrocksTestProposalViewModel? proposal;
    private ContractCorrectionPreviewViewModel? previewed;
    private OpenedPullRequest? openedPullRequest;
    private Exception? refusal;
    private Exception? decisionRefusal;
    private Type refusalOfTheRequest = typeof(DivergenceNotFoundException);
    private int journaledBefore;

    private readonly UserRefusal refusedUser;
    private SignedInUser user = SignedInUser.MemberOf(PaymentsTeam.Value, ShopTeam.Value);

    public DivergenceFollowUpSteps(UserRefusal refusedUser)
    {
        this.refusedUser = refusedUser;
        journal = new FileDivergenceDecisionJournal(directory, skipped.Add);
        Wire();
    }

    /// <summary>The scenario's journal folder, deleted after it.</summary>
    public void Dispose() => Directory.Delete(directory, recursive: true);

    /// <summary>The use cases, wired as the composition root wires them, with the journal's bound of the scenario.</summary>
    [MemberNotNull(nameof(decide), nameof(followUps), nameof(readFollowUp), nameof(proposeTest), nameof(preview), nameof(openPullRequest), nameof(retrieveOpened))]
    private void Wire()
    {
        var ownership = new OwnedApis(sources, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources)), new InMemoryContractReader());
        var declaredFiles = new TeamSpaceContracts(sources);
        var teamContracts = new TeamContractSourcesReader(ownership, sources, new TeamDeclaredContractFiles(declaredFiles), sources,
                sources, sources);
        var mappings = new TeamTrafficMappings(new TeamSpaceMappings(new NoTeamMappings(), new OrdersMapping()));
        var observedExchanges = new ObservedTrafficExchanges(new TrafficObservations(traffic, traffic, traffic));
        var divergences = new TrafficDesignSourceReader(teamContracts, contractReader, sources, mappings, observedExchanges, doubles);
        decide = new DecideDivergenceUseCase(divergences, new DivergenceDecisionSources(doubles, user), journal, doubles, bound);
        followUps = new ListDivergenceFollowUpsUseCase(divergences, doubles, journal, bound, Contributor.OfTheTeam);
        readFollowUp = new ReadDivergenceFollowUpUseCase(divergences, doubles, journal, bound, Contributor.OfTheTeam);
        proposeTest = new ProposeMicrocksTestUseCase(divergences, doubles, Contributor.OfTheTeam);
        var coverage = new ContractCoverageSourceReader(
            divergences,
            new PathPatternSourceReader(teamContracts, contractReader, observedExchanges, new TeamDictionaryFiles(new TeamSpaceSettings(new NoDictionaries(), new NoTeamAiChoices()))),
            new TrafficObservationWindows(new TrafficObservations(traffic, traffic, traffic)),
            new CoverageServers());
        var departures = new DesignContractDepartures(new ContractDeparturesOfDesign(coverage, doubles, journal, bound));
        var update = new ContractUpdateAnswers(
            departures,
            new DesignImportedContractTexts(new ImportedContractTextsOfDesign(sources)),
            new DesignTeamContracts(new TeamContractsOfDesign(new TeamContractSourcesReader(ownership, sources,
                    new TeamDeclaredContractFiles(declaredFiles), sources, sources, sources))),
            sources);
        preview = new PreviewContractUpdateUseCase(
            new GovernedUpdates(update), new ContractChangeSources(new GovernedCompatibility(new ContractCompatibilities(sources)), AdminBindings.DeclaredAndBound(sources), new EnglishLanguages(), new ScriptedDeliveryChecks(), user),
            new PlainWording());
        openPullRequest = new OpenContractUpdatePullRequestUseCase(
            new GovernedUpdates(update),
            new ContractChangeSources(new GovernedCompatibility(new ContractCompatibilities(sources)), AdminBindings.DeclaredAndBound(sources), new EnglishLanguages(), new ScriptedDeliveryChecks(), user),
            new PlainWording(),
            sources,
            new ContractChangeJournal(contractChanges, new FixedDecisionClock(), TraceDoubles.SilentContractChangeLog(), new PublishedEvents()));
        retrieveOpened = new RetrieveOpenedContractUpdateUseCase(new ContractChangeOpenings(contractChanges), Contributor.OfTheTeam);
    }

    private ContractCorrectionPreviewViewModel Previewed => previewed ?? throw new Xunit.Sdk.XunitException("no preview: " + refusal);

    private DivergenceFollowUpsViewModel Listed => listed ?? throw new InvalidOperationException("the follow-ups were not read");

    [Given(@"^Order API 1\.3, dans le dépôt payments/order-api que l'administrateur lie à payments-team, dont « POST /orders » exige « customer » avec « customer\.id » et « customer\.email » et répond 201 avec « status » parmi PENDING et PAID, et dont « GET /orders/\{orderId\} » lit une commande$")]
    public void OrderApiInTheRepository()
    {
        sources.SetUp(PaymentsTeam, new TeamSetup(new ContractSource(OrderRepository, new ContractFilePattern(File)), new DeliveryPlan(DeliveryChannel.Zip, null)));
        sources.Bind(PaymentsTeam, new RepositoryScope(Forge.GitHub, "payments/*"));
        sources.Allow(PaymentsTeam, OrderRepository);
        sources.Commit(Location, Contract, new ContractOutline(
            OrderApi, new OutlineBody(new OperationOutlines([]), new ContractTerms(new ContractReferences([], []), new PropertyNames([])))));
        sources.Revise(Contract, Updated);
        contractReader.Prepare(File, OrderContracts.OrderApi());
    }

    [Given(@"^Microcks connaît le service d'Order API 1\.3 sous l'identifiant « ([^»]+) »$")]
    public void MicrocksKnowsTheService(string identifier) => doubles.Service(OrderApi, identifier.Trim());

    [Given(@"^le flux « orders-svc » rattaché à Order API 1\.3 par une ligne de \.foundry/mappings\.yaml$")]
    public void TheFlowIsMapped()
    {
        // the mapping orders-svc → Order API 1.3 of every team folder, wired in the constructor (OrdersMapping)
    }

    [Given(@"^payments-team met à jour ses contrats en mode « ([^»]+) »$")]
    public void TheUpdateMode(string mode) =>
        doubles.Update(ContractUpdateModeExtensions.Named(mode.Trim()) ?? throw new ArgumentException(mode, nameof(mode)));

    [Given(@"^Inès a confirmé le motif « ([^»]+) »$")]
    public void InesConfirmedThePattern(string pattern) =>
        doubles.Record(PaymentsTeam, new PathPatternDecided(
            new PathConfirmation(PathPattern.Parse(pattern.Trim(), NamingOrigin.Person())),
            new PathDecisionStamp(Ines, DateTimeOffset.Parse("2026-12-04T09:00:00Z", CultureInfo.InvariantCulture))));

    [Given(@"^payments-team règle la règle « ([^»]+) » sur « ([^»]+) »$")]
    public void ARuleTreatment(string rule, string treatment) =>
        doubles.Treat(Rule(rule), RuleTreatmentExtensions.Named(treatment.Trim()) ?? throw new ArgumentException(treatment, nameof(treatment)));

    [Given(@"^payments-team suit ses écarts en mode « ([^»]+) »$")]
    public void TheTeamMode(string mode) =>
        doubles.Mode(PaymentsTeam, DivergenceModeExtensions.Named(mode.Trim()) ?? throw new ArgumentException(mode, nameof(mode)));

    [Given(@"^Order API 1\.3 suit ses écarts en mode « ([^»]+) »$")]
    public void TheApiMode(string mode)
    {
        if (DivergenceModeExtensions.Named(mode.Trim()) is { } own)
        {
            doubles.Mode(OrderApi, own);
        }
    }

    [Given(@"^le Collector de payments-team exporte 40 créations de commande de « orders-svc », dont 12 répondues avec le statut « ([^»]+) », et 8 lectures de « ([^»]+) »$")]
    public void CreationsAndHistoryReads(string status, string path)
    {
        Export(PaymentsTeam, Enumerable.Range(1, 40).Select(index => Creation(Customer, 201, Shipped(index, status))));
        Export(PaymentsTeam, Enumerable.Range(1, 8).Select(_ => new ServerCall("GET", path.Trim(), "", 200, "", "{\"events\":[]}", NoHeader)));
    }

    [Given(@"^le Collector de payments-team exporte 40 créations de commande de « orders-svc », dont 12 répondues avec le statut « ([^»]+) », les 28 autres avec « PAID »$")]
    public void CreationsOfWhichTwelveAnswer(string status) =>
        Export(PaymentsTeam, Enumerable.Range(1, 40).Select(index => Creation(Customer, 201, Shipped(index, status))));

    [Given(@"^le Collector de shop-team exporte les mêmes créations de commande de « orders-svc »$")]
    public void ShopTeamExportsTheSame() =>
        Export(ShopTeam, Enumerable.Range(1, 40).Select(index => Creation(Customer, 201, Shipped(index, "SHIPPED"))));

    [Given(@"^le Collector de payments-team exporte 40 créations de commande de « orders-svc », dont 37 sans « customer\.email »$")]
    public void CreationsWithoutEmail() =>
        Export(PaymentsTeam, Enumerable.Range(1, 40).Select(index => Creation(index <= 37 ? WithoutEmail : Customer, 201, "PAID")));

    [Given(@"^le Collector de payments-team exporte 40 créations de commande de « orders-svc », dont 37 sans « customer\.email », 12 répondues avec le statut « ([^»]+) », 2 répondues 202, toutes avec l'en-tête « ([^»]+) »$")]
    public void FourDivergences(string status, string header) =>
        Export(PaymentsTeam, Enumerable.Range(1, 40).Select(index => new ServerCall(
            "POST", "/orders", "", index > 38 ? 202 : 201,
            "{" + (index <= 37 ? WithoutEmail : Customer) + "}",
            "{\"id\":\"O-1\",\"status\":\"" + Shipped(index, status) + "\"}",
            new Dictionary<string, string> { [header.Trim()] = "req-" + index })));

    [Given(@"^le Collector de payments-team exporte 40 créations de commande de « orders-svc », dont 37 sans « customer\.email », 12 répondues avec le statut « ([^»]+) » ou « ([^»]+) », 2 répondues 202, toutes avec l'en-tête « ([^»]+) », et 8 lectures de « ([^»]+) »$")]
    public void FourDivergencesAndHistoryReads(string first, string second, string header, string path)
    {
        Export(PaymentsTeam, Enumerable.Range(1, 40).Select(index => new ServerCall(
            "POST", "/orders", "", index > 38 ? 202 : 201,
            "{" + (index <= 37 ? WithoutEmail : Customer) + "}",
            "{\"id\":\"O-1\",\"status\":\"" + Shipped(index, index % 2 == 0 ? first.Trim() : second.Trim()) + "\"}",
            new Dictionary<string, string> { [header.Trim()] = "req-" + index })));
        Export(PaymentsTeam, Enumerable.Range(1, 8).Select(_ => new ServerCall("GET", path.Trim(), "", 200, "", "{\"events\":[]}", NoHeader)));
    }

    [Given(@"^le Collector de payments-team exporte 3 créations de commande de « orders-svc » répondues avec un statut de 80 caractères$")]
    public void CreationsWithALongStatus()
    {
        Assert.Equal(80, LongStatus.Length);
        Export(PaymentsTeam, Enumerable.Range(1, 3).Select(_ => Creation(Customer, 201, LongStatus)));
    }

    [Given(@"^le journal de payments-team, borné à (\d+) décisions, en tient déjà (\d+)$")]
    public async Task ABoundedJournal(int most, int count)
    {
        bound = new DivergenceDecisionsBound(most);
        Wire();
        var other = new DivergenceDecided(
            new DivergenceVerdict(
                new DivergenceSubject(ApiIdentity.Of("Claims API", "2.0"), new DivergencePoint(new OperationKey("POST /claims"), Key("201 · status", "value-outside-enum"))),
                DivergenceChoice.ContractOutdated),
            new DivergenceStamp(Ines, DateTimeOffset.Parse("2026-12-01T09:00:00Z", CultureInfo.InvariantCulture)));
        for (var held = (await Journal(PaymentsTeam)).Count; held < count; held++)
        {
            Assert.True(await journal.RecordAsync(PaymentsTeam, other, int.MaxValue, _ => true, TestContext.Current.CancellationToken));
        }

        journaledBefore = (await Journal(PaymentsTeam)).Count;
        Assert.Equal(count, journaledBefore);
    }

    [When(@"^Inès juge le contrat en retard sur l'écart « ([^»]+) » de « ([^»]+) » d'Order API 1\.3$")]
    public async Task InesJudgesTheContractOutdated(string place, string operation)
    {
        await Decide(PaymentsTeam, place, operation, "contract-outdated", Ines);
        previewed = await RefusedAsync(() => Preview(PaymentsTeam));
    }

    [When(@"^Inès juge l'implémentation suspecte sur l'écart « ([^»]+) » de « ([^»]+) » d'Order API 1\.3$")]
    public async Task InesJudgesTheImplementationSuspect(string place, string operation)
    {
        await Decide(PaymentsTeam, place, operation, "implementation-suspect", Ines);
        proposal = await RefusedAsync(() => proposeTest.HandleAsync(new ProposeMicrocksTestQuery(PaymentsTeam, OrderApi, new OperationKey(operation.Trim())), TestContext.Current.CancellationToken));
    }

    [Given(@"^(Karim, Lecteur|Lucas, Contributeur) de payments-team, juge le contrat en retard sur l'écart « ([^»]+) » de « ([^»]+) » d'Order API 1\.3$")]
    [When(@"^(Karim, Lecteur|Lucas, Contributeur) de payments-team, juge le contrat en retard sur l'écart « ([^»]+) » de « ([^»]+) » d'Order API 1\.3$")]
    public async Task AMemberJudgesTheContractOutdated(string person, string place, string operation)
    {
        var reads = person == "Karim, Lecteur";
        SignIn(reads ? SignedInUser.ReaderOf(PaymentsTeam.Value) : SignedInUser.MemberOf(PaymentsTeam.Value));
        await Decide(PaymentsTeam, place, operation, "contract-outdated", reads ? Karim : Lucas);
        refusedUser.Refused = decisionRefusal;
    }

    [When(@"^Karim, Lecteur de payments-team, ouvre la PR d'Order API 1\.3 que Lucas a prévisualisée$")]
    public async Task AReaderOpensThePullRequest()
    {
        var digest = (await Preview(PaymentsTeam)).Digest;
        SignIn(SignedInUser.ReaderOf(PaymentsTeam.Value));
        refusedUser.Refused = await Record.ExceptionAsync(() => openPullRequest.HandleAsync(
            new OpenContractUpdatePullRequestCommand(PaymentsTeam, new ContractUpdateId(OrderApi, digest), new Reviewer("karim")), TestContext.Current.CancellationToken));
    }

    [When(@"^Léa, Contributrice de checkout-team, prévisualise la PR d'Order API 1\.3 de payments-team$")]
    public async Task AStrangerPreviews()
    {
        SignIn(SignedInUser.MemberOf("checkout-team"));
        refusedUser.Refused = await Record.ExceptionAsync(() => Preview(PaymentsTeam).AsTask());
    }

    [Then(@"^le journal de payments-team ne trace aucune décision$")]
    public async Task NoDecisionIsTraced() => Assert.Empty(await Journal(PaymentsTeam));

    [Then(@"^aucune PR n'est ouverte sur la forge$")]
    public void NothingIsOpened() => Assert.Empty(sources.Opened());

    [Then(@"^aucune PR n'est tracée au journal des changements de contrat de payments-team$")]
    public async Task NoPullRequestIsTraced() => Assert.Empty(await contractChanges.DeliveriesAsync(PaymentsTeam, TestContext.Current.CancellationToken));

    private void SignIn(SignedInUser signedIn)
    {
        user = signedIn;
        Wire();
    }

    [When(@"^Inès ignore la règle de l'écart « ([^»]+) » de « ([^»]+) » d'Order API 1\.3$")]
    public async Task InesIgnoresTheRule(string place, string operation) => await Decide(PaymentsTeam, place, operation, "rule-ignored", Ines);

    [When(@"^Karim, de shop-team, juge le contrat en retard sur l'écart « ([^»]+) » de « ([^»]+) » d'Order API 1\.3$")]
    public async Task KarimJudges(string place, string operation)
    {
        journaledBefore = (await Journal(ShopTeam)).Count + (await Journal(PaymentsTeam)).Count;
        await Decide(ShopTeam, place, operation, "contract-outdated", Karim);
    }

    [When(@"^Karim, de shop-team, demande le test Microcks de « ([^»]+) » d'Order API 1\.3$")]
    public async Task KarimAsksTheTest(string operation)
    {
        refusalOfTheRequest = typeof(DivergenceNotFoundException);
        await RefusedAsync(() => proposeTest.HandleAsync(new ProposeMicrocksTestQuery(ShopTeam, OrderApi, new OperationKey(operation.Trim())), TestContext.Current.CancellationToken));
    }

    [When(@"^Karim, de shop-team, demande la prévisualisation de la PR d'Order API 1\.3$")]
    public async Task KarimAsksThePreview()
    {
        refusalOfTheRequest = typeof(ProposedDivergenceNotFoundException);
        await RefusedAsync(() => Preview(ShopTeam));
    }

    [Given(@"^Microcks connaît aussi le service « ([^»]+) » de (.+) (\d+\.\d+)$")]
    public void MicrocksKnowsAnotherService(string identifier, string name, string version) =>
        doubles.Service(ApiIdentity.Of(name.Trim(), version), identifier.Trim());

    [Given(@"^payments-team règle le mode de suite de ces API, dans cet ordre :$")]
    public void TheApiModes(DataTable modes)
    {
        foreach (var row in modes.Rows)
        {
            doubles.Mode(
                ApiIdentity.Of(row["API"], row["version"]),
                DivergenceModeExtensions.Named(row["mode"]) ?? throw new ArgumentException(row["mode"], nameof(modes)));
        }
    }

    [When(@"^Inès demande le test Microcks de « ([^»]+) » pour (.+) (\d+\.\d+)$")]
    public async Task InesAsksTheTestOf(string operation, string name, string version)
    {
        refusalOfTheRequest = typeof(DivergenceNotFoundException);
        proposal = await RefusedAsync(() => proposeTest.HandleAsync(new ProposeMicrocksTestQuery(PaymentsTeam, ApiIdentity.Of(name.Trim(), version), new OperationKey(operation.Trim())), TestContext.Current.CancellationToken));
    }

    [When(@"^Foundry détecte les écarts de payments-team$")]
    public async Task FoundryDetects() => listed = await followUps.HandleAsync(new ListDivergenceFollowUpsQuery(PaymentsTeam), TestContext.Current.CancellationToken);

    [Then(@"^le journal de payments-team trace « ([^»]+) » sur « ([^»]+) » de « ([^»]+) », décidé par (Inès|Lucas)$")]
    public async Task TheJournalTraces(string choice, string place, string operation, string person)
    {
        var journaled = await Journal(PaymentsTeam);
        Assert.NotEmpty(journaled);
        var last = journaled[^1];
        Assert.Equal(
            new DivergenceSubject(OrderApi, new DivergencePoint(new OperationKey(operation.Trim()), Key(place, RuleAt(place).Identifier()))),
            last.Verdict.Subject);
        Assert.Equal(choice.Trim(), last.Verdict.Choice.Identifier());
        var decider = person == "Lucas" ? Lucas : Ines;
        Assert.Equal(decider, last.Stamp.Decider);
        Assert.NotNull(decided);
        Assert.Equal((choice.Trim(), decider.Name, (DateTimeOffset?)last.Stamp.DecidedAt), (decided.Choice, decided.Decider, decided.DecidedAt));
    }

    [Then(@"^la prévisualisation de la PR d'Order API 1\.3 ajoute « ([^»]+) » à l'enum de « ([^»]+) » de « ([^»]+) »$")]
    public void ThePreviewAddsToTheEnum(string value, string place, string operation)
    {
        Assert.Contains(new EnumExtension(Departed(operation, place), [value.Trim()]), Edits());
        var correction = CorrectionAt(operation, "value-outside-enum");
        Assert.Equal(CorrectionFinding.Corrected, correction.Outcome);
        Assert.Equal("diff.classifier v1", correction.Citation);
        Assert.Contains(Previewed.Diff, line => line.Text == "with what its traffic shows");
    }

    [Then(@"^seule l'opération documentée « ([^»]+) » est modifiée : aucune opération n'est ajoutée$")]
    public void OnlyTheDocumentedOperationChanges(string operation)
    {
        Assert.DoesNotContain(Edits(), edit => edit is OperationAddition);
        Assert.All(Previewed.Corrections, correction => Assert.Equal(operation.Trim(), correction.Site));
    }

    [Then(@"^aucune opération n'est ajoutée : la prévisualisation dit que « ([^»]+) » attend la confirmation de son motif de chemin$")]
    public void TheOperationAwaitsItsPattern(string operation)
    {
        Assert.DoesNotContain(Edits(), edit => edit is OperationAddition);
        var awaiting = CorrectionAt(operation, TrafficCorrector.OperationNotDocumented);
        Assert.Equal(CorrectionOutcome.PatternNotConfirmed.Identifier(), awaiting.Outcome);
        Assert.Equal(operation.Trim(), awaiting.Arguments[0]);
    }

    [Then(@"^la PR peut être ouverte sur payments/order-api, branche main$")]
    public async Task ThePullRequestCanBeOpened()
    {
        Assert.True(Previewed.Deliverable, "deliverable: " + Previewed);
        Assert.Equal(new ContractCorrectionPreviewViewModel.TargetViewModel("github", "payments/order-api", "main"), Previewed.Target);
        var id = new ContractUpdateId(OrderApi, Previewed.Digest);
        await openPullRequest.HandleAsync(new OpenContractUpdatePullRequestCommand(PaymentsTeam, id, new Reviewer("ines")), TestContext.Current.CancellationToken);
        openedPullRequest = await retrieveOpened.HandleAsync(new RetrieveOpenedContractUpdateQuery(PaymentsTeam, id), TestContext.Current.CancellationToken);
        Assert.Single(sources.Opened());
        Assert.Contains("foundry: update", sources.Opened()[0].Description().Title.Value, StringComparison.Ordinal);
    }

    // S16_La PR de mise à jour n'est pas ouverte depuis une prévisualisation qui ne montre plus la correction
    [When(@"^Inès ouvre la PR d'Order API 1\.3 depuis une prévisualisation que la correction ne tient plus$")]
    public async Task InesOpensFromAnOutdatedPreview()
    {
        var id = new ContractUpdateId(OrderApi, "a digest no preview gave");
        openedPullRequest = await RefusedAsync(async () =>
        {
            await openPullRequest.HandleAsync(new OpenContractUpdatePullRequestCommand(PaymentsTeam, id, new Reviewer("ines")), TestContext.Current.CancellationToken);
            return await retrieveOpened.HandleAsync(new RetrieveOpenedContractUpdateQuery(PaymentsTeam, id), TestContext.Current.CancellationToken);
        });
    }

    [Then(@"^l'ouverture est refusée : « ([^»]+) », aucune PR n'est ouverte$")]
    public void TheOpeningIsRefused(string reason)
    {
        Assert.Equal(reason, Assert.IsType<ContractCorrectionOutdatedException>(refusal).Message);
        Assert.Null(openedPullRequest);
        Assert.Empty(sources.Opened());
    }

    [Then(@"^la PR ouverte est tracée au journal des changements de contrat de payments-team, par Inès$")]
    public void TheOpeningIsJournaled()
    {
        var opened = openedPullRequest ?? throw new InvalidOperationException("no pull request opened");
        Assert.Equal(
            ["update|" + opened.Address + "|ines"],
            contractChanges.Deliveries(PaymentsTeam).Select(delivered =>
                delivered.Changed.Change.Text() + "|" + delivered.Delivered.Address.Value + "|" + delivered.Delivered.Stamp.Reviewer.Name));
    }

    [Then(@"^elle ajoute l'opération « ([^»]+) », avec le paramètre de chemin « ([^»]+) » et la réponse (\d{3})$")]
    public void ItAddsTheOperation(string operation, string parameter, string status)
    {
        Assert.Contains(
            new OperationAddition(new OperationKey(operation.Trim()), new AddedOperation([parameter.Trim()], new AddedResponse(status, TrafficCorrector.ObservedResponse))),
            Edits());
        Assert.Equal(operation.Trim(), CorrectionAt(operation, TrafficCorrector.OperationNotDocumented).Arguments[0]);
    }

    [Then(@"^Foundry propose de lancer le test Microcks de « ([^»]+) » d'Order API 1\.3, service « ([^»]+) »$")]
    public void FoundryProposesTheTest(string operation, string service)
    {
        var proposed = proposal ?? throw new Xunit.Sdk.XunitException("no test proposed: " + refusal);
        Assert.Equal(
            new MicrocksTestProposalViewModel("Order API", "1.3", operation.Trim(), service.Trim(), FollowUpDoubles.Microcks + "/tests/create?service=" + service.Trim(), false),
            proposed);
    }

    [Then(@"^le contrat d'Order API 1\.3 reste inchangé : aucune modification n'est proposée$")]
    public async Task TheContractStaysAsItIs()
    {
        previewed = await Preview(PaymentsTeam);
        TheContractIsNotChanged();
    }

    [Then(@"^aucune modification n'est proposée$")]
    public void TheContractIsNotChanged()
    {
        Assert.Equal(0, Previewed.Corrected);
        Assert.Empty(Edits());
        Assert.Equal(Contract, Previewed.Revised);
        Assert.False(Previewed.Deliverable);
    }

    [Then(@"^la suite des écarts de « ([^»]+) » d'Order API 1\.3 est :$")]
    public void TheFollowUps(string operation, DataTable expected) =>
        Assert.Equal(
            expected.Rows.Select(row => string.Join(" | ", row["écart"], row["règle"], row["traitement"], row["alerte"], row["PR"])),
            Listed.FollowUps
                .Where(followUp => followUp.Divergence.Operation == operation.Trim())
                .Select(followUp => string.Join(
                    " | ", Place(followUp.Divergence), followUp.Divergence.Rule, followUp.Treatment, YesNo(followUp.Alert), followUp.PullRequest)));

    [Then(@"^payments-team compte (\d+) alertes?$")]
    public async Task TheAlerts(int alerts)
    {
        listed = await followUps.HandleAsync(new ListDivergenceFollowUpsQuery(PaymentsTeam), TestContext.Current.CancellationToken);
        Assert.Equal(alerts, Listed.Alerts);
        Assert.Equal(alerts, Listed.FollowUps.Count(followUp => followUp.Alert));
    }

    [Then(@"^aucune PR n'est ouverte et aucun pipeline n'échoue$")]
    public void NoPullRequestNoFailure()
    {
        Assert.Empty(sources.Opened());
        Assert.Empty(Edits());
        Assert.All(Listed.FollowUps, followUp => Assert.True(followUp.Alert || followUp.PullRequest is "none" or "on-demand", "a follow-up is an alert or nothing"));
        Assert.Equal("alert-pr-on-demand", Listed.Mode);
    }

    [Then(@"^l'écart « ([^»]+) » de « ([^»]+) » donne une alerte « (oui|non) » et une PR « ([^»]+) »$")]
    public async Task TheFollowUpOf(string place, string operation, string alert, string pullRequest)
    {
        listed = await followUps.HandleAsync(new ListDivergenceFollowUpsQuery(PaymentsTeam), TestContext.Current.CancellationToken);
        var followUp = Listed.FollowUps.FirstOrDefault(view => view.Divergence.Operation == operation.Trim() && Place(view.Divergence) == place.Trim())
            ?? throw new Xunit.Sdk.XunitException("no follow-up of " + place + " in " + string.Join(", ", Listed.FollowUps));
        Assert.Equal((alert, pullRequest.Trim()), (YesNo(followUp.Alert), followUp.PullRequest));
    }

    [Then(@"^l'écart « ([^»]+) » de « ([^»]+) » porte le choix « ([^»]+) »$")]
    public async Task TheChoiceOf(string place, string operation, string choice)
    {
        listed = await followUps.HandleAsync(new ListDivergenceFollowUpsQuery(PaymentsTeam), TestContext.Current.CancellationToken);
        var followUp = Listed.FollowUps.FirstOrDefault(view => view.Divergence.Operation == operation.Trim() && Place(view.Divergence) == place.Trim())
            ?? throw new Xunit.Sdk.XunitException("no follow-up of " + place + " in " + string.Join(", ", Listed.FollowUps));
        Assert.Equal(choice.Trim(), followUp.Choice);
    }

    [Then(@"^la prévisualisation de la PR d'Order API 1\.3 propose ces corrections :$")]
    public void ThePreviewProposes(DataTable expected) =>
        Assert.Equal(
            expected.Rows.Select(row => string.Join(" | ", row["règle"], row["écart"], row["correction"], row["issue"])),
            Previewed.Corrections.Select(correction => string.Join(" | ", correction.Rule, correction.Arguments[0], correction.Correction, correction.Outcome)));

    [Then(@"^les modes de suite par API sont, dans l'ordre :$")]
    public void TheApiModesInOrder(DataTable expected) =>
        Assert.Equal(
            expected.Rows.Select(row => string.Join(" | ", row["API"], row["version"], row["mode"])),
            Listed.Apis.Select(api => string.Join(" | ", api.ApiName, api.ApiVersion, api.Mode)));

    [Then(@"^la prévisualisation de la PR d'Order API 1\.3, sans que personne n'ait jugé, corrige (\d+) écarts?$")]
    public async Task ThePreviewWithoutJudgement(int corrected)
    {
        Assert.Empty(await Journal(PaymentsTeam));
        previewed = await Preview(PaymentsTeam);
        Assert.Equal(corrected, Previewed.Corrected);
    }

    [Then(@"^le journal de payments-team tient (\d+) décisions?$")]
    public async Task TheJournalHolds(int count)
    {
        Assert.Equal(count, (await Journal(PaymentsTeam)).Count);
        Assert.NotNull(decided);
    }

    [Then(@"^la décision est refusée : « ([^»]+) », rien n'est écrit$")]
    public async Task TheDecisionIsRefused(string reason)
    {
        AssertRefused(reason, decisionRefusal, typeof(DivergenceNotFoundException));
        Assert.Equal(journaledBefore, (await Journal(ShopTeam)).Count + (await Journal(PaymentsTeam)).Count);
    }

    [Then(@"^la demande est refusée : « ([^»]+) »$")]
    public void TheRequestIsRefused(string reason) => AssertRefused(reason, refusal, refusalOfTheRequest);

    [Then(@"^la prévisualisation de la PR d'Order API 1\.3 laisse « ([^»]+) » en l'état : « ([^»]+) »$")]
    public void ThePreviewLeavesIt(string place, string outcome)
    {
        var correction = CorrectionAt("POST /orders", "value-outside-enum");
        Assert.Equal(outcome.Trim(), correction.Outcome);
        Assert.Equal(place.Trim(), correction.Arguments[0]);
    }

    [Then(@"^le statut de 80 caractères ne figure ni dans le journal ni dans la prévisualisation$")]
    public async Task TheLongStatusIsNowhere()
    {
        Assert.NotEmpty(await Journal(PaymentsTeam));
        Assert.DoesNotContain(await Journal(PaymentsTeam), decided => decided.ToString().Contains(LongStatus, StringComparison.Ordinal));
        Assert.DoesNotContain(
            Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories),
            file => System.IO.File.ReadAllText(file).Contains(LongStatus, StringComparison.Ordinal));
        var shown = new[] { Previewed.ToString(), Previewed.Title, Previewed.Body, Previewed.Revised }
            .Concat(Previewed.Diff.Select(line => line.Text))
            .Concat(Previewed.Corrections.SelectMany(correction => correction.Arguments.Append(correction.Correction)));
        Assert.DoesNotContain(shown, text => text.Contains(LongStatus, StringComparison.Ordinal));
        Assert.DoesNotContain(Edits(), edit => edit.ToString()!.Contains(LongStatus, StringComparison.Ordinal));
    }

    private async Task Decide(TeamSpaceId teamSpaceId, string place, string operation, string choice, Decider decider)
    {
        refusal = null;
        decisionRefusal = null;
        decided = null;
        var (part, location, name) = Parsed(place);
        var rule = Rule(location, part).Identifier();
        var reference = new DivergenceId(OrderApi.Name.Value, OrderApi.Version.Value, operation.Trim(), part, location, name, rule);
        try
        {
            await decide.HandleAsync(new DecideDivergenceCommand(teamSpaceId, reference, choice, decider), TestContext.Current.CancellationToken);
            decided = await readFollowUp.HandleAsync(new ReadDivergenceFollowUpQuery(teamSpaceId, reference), TestContext.Current.CancellationToken);
        }
        catch (Exception refused) when (refused is not Xunit.Sdk.XunitException)
        {
            refusal = refused;
            decisionRefusal = refused;
        }
    }

    /// <summary>« request · customer.email » → (request, body, customer.email); « 201 · header x-request-id » → (201, header, x-request-id); « 202 » → (202, status, "").</summary>
    private static (string Part, string Location, string Name) Parsed(string place)
    {
        var parts = place.Trim().Split(Separator, 2);
        if (parts.Length == 1)
        {
            return (parts[0], Status, string.Empty);
        }
        var field = parts[1].Split(' ', 2);
        return field.Length > 1 ? (parts[0], field[0], field[1]) : (parts[0], Body, field[0]);
    }

    /// <summary>The rule a scenario's place speaks of: a status not declared, a header not declared, a required field left out, else a value outside its enumeration.</summary>
    private static DivergenceRule Rule(string location, string part) =>
        location switch
        {
            Status => DivergenceRule.StatusNotDeclared,
            "header" => DivergenceRule.HeaderNotDeclared,
            _ => part == "request" ? DivergenceRule.RequiredFieldAbsent : DivergenceRule.ValueOutsideEnum,
        };

    private static DivergenceRule RuleAt(string place)
    {
        var (part, location, _) = Parsed(place);
        return Rule(location, part);
    }

    private static DivergenceRule Rule(string identifier) => DivergenceRule.Values.First(rule => rule.Identifier() == identifier.Trim());

    private static DivergenceKey Key(string place, string rule)
    {
        var (part, location, names) = Parsed(place);
        return new DivergenceKey(
            new DivergencePlace(part, new DivergenceField(Enum.Parse<DivergenceLocation>(location, ignoreCase: true), new FieldPath([.. names.Length == 0 ? [] : names.Split('.')]))),
            Rule(rule));
    }

    private static DepartedField Departed(string operation, string place)
    {
        var parts = place.Trim().Split(Separator, 2);
        return new DepartedField(new OperationKey(operation.Trim()), new FieldPlace(parts[0], new FieldTrail(Body, [.. parts[1].Split('.')])));
    }

    /// <summary>« request · customer.email », « 201 · header x-request-id », « 202 ».</summary>
    private static string Place(DivergenceId divergence)
    {
        if (divergence.Location == Status)
        {
            return divergence.Part;
        }
        var field = divergence.Location == Body ? divergence.Field : divergence.Location + " " + divergence.Field;
        return divergence.Part + Separator + field;
    }

    private static string YesNo(bool alert) => alert ? "oui" : "non";

    private async ValueTask<ContractCorrectionPreviewViewModel> Preview(TeamSpaceId teamSpaceId)
    {
        return await preview.PreviewAsync(new PreviewContractUpdateQuery(teamSpaceId, OrderApi, new Reviewer("ines")), TestContext.Current.CancellationToken);
    }

    private async Task<T?> RefusedAsync<T>(Func<ValueTask<T>> asked)
        where T : class
    {
        // a refusal left by an earlier step never stands for this one (S8: isolation)
        refusal = null;
        try
        {
            return await asked();
        }
        catch (Exception refused) when (refused is not Xunit.Sdk.XunitException)
        {
            refusal = refused;
            return null;
        }
    }

    /// <summary>The decision keeps its own refusal: a preview or proposal step that follows it never hides or replaces it.</summary>
    private void AssertRefused(string reason, Exception? refusal, Type kind)
    {
        Assert.Equal(reason.Trim(), refusal?.Message ?? "none");
        if (reason.Trim() == DivergenceDecisionsFullException.Reason)
        {
            Assert.Equal(bound.Most, Assert.IsType<DivergenceDecisionsFullException>(refusal).Limit);
            return;
        }
        Assert.IsType(kind, refusal);
        var named = refusal switch
        {
            DivergenceNotFoundException notFound => notFound.Divergence,
            ProposedDivergenceNotFoundException notFound => notFound.Api,
            _ => throw new Xunit.Sdk.XunitException("not a DivergenceNotFound refusal: " + refusal),
        };
        Assert.False(string.IsNullOrWhiteSpace(named));
    }

    private CorrectionFinding CorrectionAt(string operation, string rule) =>
        Previewed.Corrections.FirstOrDefault(correction => correction.Site == operation.Trim() && correction.Rule == rule)
            ?? throw new Xunit.Sdk.XunitException("no " + rule + " at " + operation + " in " + string.Join(", ", Previewed.Corrections));

    private IReadOnlyList<IContractEdit> Edits() => [.. sources.Edits().SelectMany(edits => edits)];

    /// <summary>The decisions of the team space, read back from its journal file, every line read.</summary>
    private async Task<IReadOnlyList<DivergenceDecided>> Journal(TeamSpaceId teamSpaceId)
    {
        var decisions = await journal.DecisionsAsync(teamSpaceId, int.MaxValue, TestContext.Current.CancellationToken);
        Assert.Empty(skipped);
        return decisions;
    }

    private void Export(TeamSpaceId teamSpaceId, IEnumerable<ServerCall> calls) => traffic.Export(teamSpaceId, "orders-svc", calls);

    private static string Shipped(int index, string status) => index % 10 is >= 1 and <= 3 ? status : "PAID";

    private static ServerCall Creation(string customer, int status, string answered) =>
        new("POST", "/orders", "", status, "{" + customer + "}", "{\"id\":\"O-1\",\"status\":\"" + answered + "\"}", NoHeader);

    /// <summary>The mapping orders-svc → Order API 1.3 of every team folder's <c>.foundry/mappings.yaml</c>.</summary>
    private sealed class OrdersMapping : ITeamTrafficMappingsGateway
    {
        public ValueTask<TrafficMappings> TrafficAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Traffic(teamSpaceId));

        public TrafficMappings Traffic(TeamSpaceId teamSpaceId) => new([new TrafficMapping("orders-svc", OrderApi)]);
    }

    private sealed class EnglishLanguages : IPullRequestLanguagesGateway
    {
        public ValueTask<Language> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Language.English);
    }

    /// <summary>The words of the pull request, as the entry point's message files give them.</summary>
    private sealed class PlainWording : IContractUpdateWording
    {
        public string Title(Language language, string path) => "foundry: update " + path + " to its observed traffic";

        public string Body(Language language, string author, ContractCorrectionDraft correction, ProposedCompatibility compatibility) =>
            "Asked for by " + author + ": " + correction.Corrected() + " changes.";
    }
}
