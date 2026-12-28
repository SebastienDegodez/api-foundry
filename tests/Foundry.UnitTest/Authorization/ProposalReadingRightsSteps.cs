using System.Globalization;
using Foundry.Application.Proposal;
using Foundry.Application.Shared;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.NominalExamples;
using Reqnroll;

// Bindings of proposal-reading-rights.feature: each reading runs as a use case, without the HTTP API in front of it. The
// refused ones hold ports that note every call, so that a refusal that came after a reading fails the scenario.
namespace Foundry.UnitTest.Authorization;

[Binding]
[Scope(Tag = "proposal-reading-rights")]
public sealed class ProposalReadingRightsSteps(UserRefusal refusal)
{
    private static readonly ProposalId Proposal = new("acme-payments-1.0");
    private static readonly ContractDocument Contract = new("acme-payments.yaml", "openapi: 3.1.0");
    private static readonly CorrelationView Correlation = new("X-Correlation-Id", false);
    private static readonly ApiIdentity Api = new(new ApiName("acme-payments"), new ApiVersion("1.0"));
    private static readonly ReviewItemKey Example = new(new OperationKey("GET /payments"), new ItemName("One payment"));
    private static readonly TeamFolderChangeId FolderChange =
        new(new DictionaryEdit("currencies.csv", "code\nEUR\n"), RepositoryBranch.Of(Forge.GitHub, "acme/payments", "main"));

    private readonly InMemoryDecisionJournal journal = new();
    private readonly UnreadPorts ports = new();
    private DecisionHistoryViewModel? history;

    [Given(@"^une décision de (\S+) dans (\S+)$")]
    public void ADecision(string person, string space) => journal.Record(new TeamSpaceId(space), new ProposalItemDecided(
        new DecidedItem(Proposal, Example),
        new Ruling(Verdict.Accepted(), new DecisionStamp(new Reviewer(person), DateTimeOffset.Parse("2026-11-16T10:42:00Z", CultureInfo.InvariantCulture)))));

    [When(@"^\S+, (?:de )?(.+), lit les décisions de (\S+)$")]
    public async Task ReadDecisions(string person, string space) =>
        history = await new ListDecisionsUseCase(journal, new InMemoryProposalRepository(), SignedInUser.Described(person))
            .HandleAsync(ListDecisionsQuery.Of(new TeamSpaceId(space)), Token);

    [When(@"^\S+, (?:de )?(.+), demande à (\S+) « (.+) »$")]
    public async Task Ask(string person, string space, string reading) =>
        refusal.Refused = await Record.ExceptionAsync(() => ReadAsync(reading, new TeamSpaceId(space), SignedInUser.Described(person)));

    [Then(@"^elle voit (?:sa décision|la décision de Claire)$")]
    public void TheDecisionIsSeen() => Assert.Equal(Example, Assert.Single(history!.Entries).Item);

    [Then(@"^rien de \S+ n'a été lu$")]
    public void NothingWasRead() => Assert.Empty(ports.Calls);

    [Then(@"^sa lecture commence$")]
    public void TheReadingBegins()
    {
        Assert.IsType<PortCalledException>(refusal.Refused);
        Assert.NotEmpty(ports.Calls);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private Task ReadAsync(string reading, TeamSpaceId space, IUserAuthorization user) => reading switch
    {
        "une proposition" => new RetrieveProposalUseCase(Proposals, user).HandleAsync(new RetrieveProposalQuery(Proposal, space), Token),
        "le résumé des propositions ouvertes" => new SummarizeOpenProposalsUseCase(Proposals, user).HandleAsync(new SummarizeOpenProposalsQuery(space), Token),
        "le contrat d'une proposition" => new RetrieveSourceContractUseCase(Proposals, user).HandleAsync(new RetrieveSourceContractQuery(Proposal, space), Token),
        "la proposition d'un retrait" => new RetrieveWithdrawalUseCase(Proposals, user).HandleAsync(new RetrieveWithdrawalQuery(space, Proposal), Token),
        "le contrôle d'une valeur corrigée" => new ValidateEditedValueUseCase(Proposals, ports.Of<IValueConformance>(), user)
            .HandleAsync(new ValidateEditedValueQuery(Proposal, space, Example, new ValueEdit("response.body.id", "PAY-1")), Token),
        "la couverture des opérations" => new ReportOperationCoverageUseCase(Proposals, user)
            .HandleAsync(new ReportOperationCoverageQuery(Proposal, space, [Example.Operation]), Token).AsTask(),
        "les traces des scénarios" => new ReportScenarioTracesUseCase(Proposals, user).HandleAsync(new ReportScenarioTracesQuery(Proposal, space), Token),
        "les notes sur les valeurs" => new ReportValueNotesUseCase(Proposals, user).HandleAsync(new ReportValueNotesQuery(Proposal, space), Token).AsTask(),
        "les contrats proposés" => new ListProposedContractsUseCase(ProposedContracts, user).HandleAsync(new ListProposedContractsQuery(space), Token),
        "un contrat proposé" => new RetrieveProposedContractUseCase(ProposedContracts, user).HandleAsync(new RetrieveProposedContractQuery(space, "contract-1"), Token),
        _ => ReadDeliveryAsync(reading, space, user),
    };

    private Task ReadDeliveryAsync(string reading, TeamSpaceId space, IUserAuthorization user) => reading switch
    {
        "les décisions" => new ListDecisionsUseCase(ports.Of<IKeptDecisionsGateway>(), Proposals, user).HandleAsync(ListDecisionsQuery.Of(space), Token),
        "les changements de contrat" => new ListContractChangesUseCase(ports.Of<IKeptContractChangesGateway>(), user).HandleAsync(new ListContractChangesQuery(space), Token),
        "les exemples livrés" => new ListDeliveredExamplesUseCase(ports.Of<IKeptDeliveredExamplesGateway>(), ports.Of<IKeptMicrocksReadingsGateway>(),
            TimeSpan.FromDays(1), TimeProvider.System, user).HandleAsync(new ListDeliveredExamplesQuery(space), Token),
        "l'aperçu d'une livraison" => new PreviewDeliveryUseCase(Proposals, Deliveries, user).HandleAsync(new PreviewDeliveryQuery(Proposal, space), Token).AsTask(),
        "les contrôles d'une livraison" => new CheckDeliveryUseCase(Proposals, Deliveries, user).HandleAsync(new CheckDeliveryQuery(Proposal.Value, space), Token).AsTask(),
        "l'export d'une livraison" => new ExportDeliveryUseCase(Proposals, Deliveries, Archives, user).HandleAsync(new ExportDeliveryQuery(Proposal, space), Token).AsTask(),
        "l'archive des exemples" => new DownloadExamplesArchiveUseCase(Proposals, Archives, user).HandleAsync(new DownloadExamplesArchiveQuery(Proposal, space), Token).AsTask(),
        _ => ReadPullRequestAsync(reading, space, user),
    };

    private Task ReadPullRequestAsync(string reading, TeamSpaceId space, IUserAuthorization user) => reading switch
    {
        "la description d'une pull request" => new PreparePullRequestDescriptionUseCase(Proposals, Deliveries, user)
            .HandleAsync(new PreparePullRequestDescriptionQuery(Proposal, space), Token),
        "la fusion automatique" => new RetrieveAutomaticMergeUseCase(Proposals, ports.Of<IAutomaticMergeRepository>(), ports.Of<ITeamAcceptanceRules>(), user)
            .HandleAsync(new RetrieveAutomaticMergeQuery(Proposal, space), Token),
        "la pull request d'une proposition" => new RetrieveOpenedPullRequestUseCase(Proposals, ports.Of<IOpenedPullRequestSources>(), user)
            .HandleAsync(new RetrieveOpenedPullRequestQuery(Proposal, space), Token).AsTask(),
        "la pull request d'une correction" => new RetrieveOpenedContractCorrectionUseCase(ports.Of<IOpenedContractChanges>(), user)
            .HandleAsync(new RetrieveOpenedContractCorrectionQuery(space, new ContractCorrectionId(Contract.Name, "digest")), Token).AsTask(),
        "la pull request d'une mise à jour" => new RetrieveOpenedContractUpdateUseCase(ports.Of<IOpenedContractChanges>(), user)
            .HandleAsync(new RetrieveOpenedContractUpdateQuery(space, new ContractUpdateId(Api, "digest")), Token).AsTask(),
        "la pull request du dossier d'équipe" => new RetrieveOpenedTeamFolderPullRequestUseCase(ports.Of<ITeamFolderRevisionSources>(), ports.Of<IPullRequestForgeGateway>(), user)
            .HandleAsync(new RetrieveOpenedTeamFolderPullRequestQuery(space, FolderChange), Token).AsTask(),
        _ => ReadWorkflowAsync(reading, space, user),
    };

    private Task ReadWorkflowAsync(string reading, TeamSpaceId space, IUserAuthorization user) => reading switch
    {
        "l'aperçu des workflows de scénarios" => new PreviewScenarioWorkflowsUseCase(ScenarioWorkflows, Checks, ports.Of<IContractLinkProposals>(), user)
            .PreviewAsync(new PreviewScenarioWorkflowsQuery(space, Contract, []), Token).AsTask(),
        "le fichier d'un workflow de scénario" => new DownloadScenarioWorkflowUseCase(ScenarioWorkflows, Checks, user)
            .DownloadAsync(new DownloadScenarioWorkflowQuery(space, Contract, [], "pay", "digest"), Token).AsTask(),
        "les liens du contrat" => new DownloadContractLinksUseCase(ScenarioWorkflows, ports.Of<IContractLinkProposals>(), user)
            .DownloadAsync(new DownloadContractLinksQuery(space, Contract, [], "digest"), Token).AsTask(),
        "l'aperçu des workflows du trafic" => new PreviewTrafficWorkflowsUseCase(TrafficWorkflows, Checks, user)
            .PreviewAsync(new PreviewTrafficWorkflowsQuery(space, Contract, Correlation), Token).AsTask(),
        "le fichier d'un workflow du trafic" => new DownloadTrafficWorkflowUseCase(TrafficWorkflows, Checks, user)
            .DownloadAsync(new DownloadTrafficWorkflowQuery(space, Contract, Correlation, "pay", "digest"), Token).AsTask(),
        "le contrat tiré du trafic" => new DownloadTrafficContractUseCase(ProposedContracts, Checks, ports.Of<ITrafficContractConsolidation>(), user)
            .DownloadAsync(new DownloadTrafficContractQuery(space, "payments", "digest"), Token).AsTask(),
        _ => throw new ArgumentOutOfRangeException(nameof(reading), reading, "No reading of this name."),
    };

    private IProposalRepository Proposals => ports.Of<IProposalRepository>();

    private IProposedContractRepository ProposedContracts => ports.Of<IProposedContractRepository>();

    private IDeliverySources Deliveries => ports.Of<IDeliverySources>();

    private IArchiveWriterGateway Archives => ports.Of<IArchiveWriterGateway>();

    private IAsyncDeliveryChecks Checks => ports.Of<IAsyncDeliveryChecks>();

    private IScenarioWorkflowComposition ScenarioWorkflows => ports.Of<IScenarioWorkflowComposition>();

    private ITrafficWorkflowComposition TrafficWorkflows => ports.Of<ITrafficWorkflowComposition>();
}
