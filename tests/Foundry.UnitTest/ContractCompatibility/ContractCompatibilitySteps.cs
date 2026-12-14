using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design;
using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.Design;
// Bindings of contract-compatibility.feature: the scenarios audit the contracts of payments-team with
// AuditContractsUseCase, then enter through PreviewContractCorrectionUseCase of Proposal and decision, wired to Contract
// governance's ContractCorrectionAnswers and ContractCompatibilities as a composition root wires them; every gateway is
// the in-memory CorrectionSources, whose editor answers the version of Order API a scenario says Foundry proposes and
// whose shape reader answers the shapes of OrderShapes. S8 opens the pull request of the preview through
// OpenContractCorrectionPullRequestUseCase, on the forge double of CorrectionSources.
using Foundry.Infrastructure.Proposals;
using Foundry.UnitTest.NominalExamples;
using System.Diagnostics.CodeAnalysis;
using Foundry.Application.ContractAudits;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Contract;
using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.UnitTest.ContractAudits;
using Foundry.UnitTest.ContractCorrection;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.DeliveryPreview;
using Foundry.UnitTest.Proposal;
using Foundry.UnitTest.TeamContext;
using Reqnroll;
using static Foundry.UnitTest.ContractCompatibility.OrderShapes;

namespace Foundry.UnitTest.ContractCompatibility;

[Binding]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class ContractCompatibilitySteps
{
    private const string File = "openapi.yaml";

    private static readonly TeamSpaceId PaymentsTeam = new("payments-team");
    private static readonly RepositoryName OrderRepository = new(Forge.GitHub, "payments/order-api");
    private static readonly ContractLocation Location = ContractLocation.Of(Forge.GitHub, OrderRepository.Value, "main", File);
    private static readonly Reviewer Ines = new("ines");
    private static readonly Dictionary<string, string> Compatibilities = new() { ["cassant"] = "breaking", ["compatible"] = "compatible", ["inchangé"] = "unchanged" };

    private readonly CorrectionSources sources = new();
    private readonly AuditContractsUseCase auditContracts;
    private readonly PreviewContractCorrectionUseCase preview;
    private readonly OpenContractCorrectionPullRequestUseCase openPullRequest;
    private string version = string.Empty;
    private string current = string.Empty;
    private ContractCorrectionPreviewViewModel? previewed;

    public ContractCompatibilitySteps()
    {
        var ownership = new OwnedApis(sources, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources)), new InMemoryContractReader());
        var declaredFiles = new TeamSpaceContracts(sources);
        var owned = new OwnedAuditSourceReader(
            sources,
            ownership,
            new TeamDeclaredRepositories(declaredFiles),
            new TeamPrimarySources(new TeamSpacePrimarySources(new GitIsPrimary())));
        auditContracts = new AuditContractsUseCase(
            new DesignTeamContracts(new TeamContractsOfDesign(new TeamContractSourcesReader(ownership, sources,
                    new TeamDeclaredContractFiles(declaredFiles), sources, sources, sources))),
            sources,
            new TeamAuditRuleChoices(new TeamSpaceAuditRules(new NoAuditRuleChoices())),
            new StoppedClock(),
            sources,
            owned,
            sources);
        var correctContract = new ContractCorrectionAnswers(
            owned,
            new DesignImportedContractTexts(new ImportedContractTextsOfDesign(sources)),
            new DesignTeamContracts(new TeamContractsOfDesign(new TeamContractSourcesReader(ownership, sources,
                    new TeamDeclaredContractFiles(declaredFiles), sources, sources, sources))),
            sources,
            sources);
        preview = new PreviewContractCorrectionUseCase(
            new GovernedCorrections(correctContract),
            new GovernedCompatibility(new ContractCompatibilities(sources)),
            AdminBindings.DeclaredAndBound(sources),
            new EnglishLanguages(),
            new CompatibilityWording(),
            new ScriptedDeliveryChecks());
        openPullRequest = new OpenContractCorrectionPullRequestUseCase(
            new GovernedCorrections(correctContract),
            new GovernedCompatibility(new ContractCompatibilities(sources)),
            AdminBindings.DeclaredAndBound(sources),
            new EnglishLanguages(),
            new CompatibilityWording(),
            sources,
            new ScriptedDeliveryChecks(),
            new ContractChangeJournal(new InMemoryContractChangeJournal(), new FixedDecisionClock(), TraceDoubles.SilentContractChangeLog()));
    }

    [Given(@"^Order API 1\.3\.0 dans « openapi\.yaml » du dépôt payments/order-api de payments-team, auditée$")]
    public void OrderApi130InTheRepository() => InTheRepository("1.3.0");

    [Given(@"^Order API « v1 » dans « openapi\.yaml » du dépôt payments/order-api de payments-team, auditée$")]
    public void OrderApiV1InTheRepository() => InTheRepository("v1");

    [Given(@"^la version que Foundry propose retire PAID de l'enum status$")]
    public void FoundryProposesToRemovePaid() => Proposes(Variant.PaidRemoved);

    [Given(@"^la version que Foundry propose rend customer.email facultatif dans la requête de création de commande$")]
    public void FoundryProposesAnOptionalEmail() => Proposes(Variant.EmailOptional);

    [Given(@"^la version que Foundry propose ajoute SHIPPED à l'enum status des réponses$")]
    public void FoundryProposesToAddShipped() => Proposes(Variant.ShippedAdded);

    [Given(@"^la version que Foundry propose exige customer.phone dans la requête de création de commande$")]
    public void FoundryProposesARequiredPhone() => Proposes(Variant.PhoneRequired);

    [Given(@"^la version que Foundry propose retire l'opération GET /orders/\{orderId\}$")]
    public void FoundryProposesToRemoveTheReading() => Proposes(Variant.ReadRemoved);

    [Given(@"^la version que Foundry propose ne change que la description de la création de commande$")]
    public void FoundryProposesANewDescription() => Proposes(Variant.DescriptionChanged);

    [When(@"^Inès ouvre la prévisualisation de « (.*)»$")]
    public async Task InesOpensThePreviewOf(string contract) =>
        previewed = await preview.PreviewAsync(new PreviewContractCorrectionQuery(PaymentsTeam, contract.Trim(), Ines), TestContext.Current.CancellationToken);

    [When(@"^Inès ouvre la pull request de la prévisualisation de « (.*)»$")]
    public async Task InesOpensThePullRequestOfThePreviewOf(string contract)
    {
        await InesOpensThePreviewOf(contract);
        await openPullRequest.HandleAsync(new OpenContractCorrectionPullRequestCommand(PaymentsTeam, previewed!.Contract, previewed.Digest, Ines), TestContext.Current.CancellationToken);
    }

    [Given(@"^la version que Foundry propose est trop grande pour être comparée$")]
    public void FoundryProposesATooLargeContract()
    {
        Proposes(Variant.PaidRemoved);
        sources.Unreadable(Variant.PaidRemoved.Text(version));
    }

    [Then(@"^« diff.classifier v1 » marque le contrat non classé$")]
    public void TheClassifierCouldNotClassify() =>
        Assert.Equal(["diff.classifier v1", "unavailable"], [Compatibility().Algorithm, Compatibility().Compatibility]);

    [Then(@"^aucune version n'est suggérée$")]
    public void NoVersionAtAll() =>
        Assert.Equal([string.Empty, string.Empty], [Compatibility().CurrentVersion, Compatibility().SuggestedVersion]);

    [Then(@"^« diff\.classifier v1 » marque le contrat (cassant|compatible|inchangé)$")]
    public void TheClassifierMarksTheContract(string compatibility) =>
        Assert.Equal(["diff.classifier v1", Compatibilities[compatibility]], [Compatibility().Algorithm, Compatibility().Compatibility]);

    [Then(@"^« diff.classifier v1 » marque le contrat risqué pour les clients, en avertissement$")]
    public void TheClassifierMarksTheContractRisky() =>
        Assert.Equal(["diff.classifier v1", "risky"], [Compatibility().Algorithm, Compatibility().Compatibility]);

    [Then(@"^la description de la pull request dit le contrat cassant, par « diff\.classifier v1 », avec la version 2\.0\.0 suggérée$")]
    public void ThePullRequestSaysItBreaks() =>
        Assert.Equal("breaking by diff.classifier v1, 1.3.0 → 2.0.0", sources.Opened()[0].Description().Body.Value);

    [Then(@"^les changements sont :$")]
    public void TheChangesAre(DataTable table) =>
        Assert.Equal(
            table.Rows.Select(row => new[] { Value(row, "opération"), Value(row, "partie"), Value(row, "emplacement"), Value(row, "changement"), Value(row, "valeur"), Value(row, "verdict") }),
            Compatibility().Changes.Select(Row));

    [Then(@"^aucun changement n'est listé$")]
    public void NoChangeIsListed() => Assert.Empty(Compatibility().Changes);

    [Then(@"^la version (\S+) est suggérée à la place de (\S+)$")]
    public void TheVersionIsSuggested(string suggested, string currentVersion) =>
        Assert.Equal([currentVersion, suggested], [Compatibility().CurrentVersion, Compatibility().SuggestedVersion]);

    [Then(@"^aucune version n'est suggérée à la place de « (\S+) »$")]
    public void NoVersionIsSuggested(string currentVersion) =>
        Assert.Equal([currentVersion, string.Empty], [Compatibility().CurrentVersion, Compatibility().SuggestedVersion]);

    private ProposedCompatibility Compatibility() =>
        (previewed ?? throw new InvalidOperationException("No preview was opened")).Compatibility;

    private void InTheRepository(string written)
    {
        version = written;
        current = Variant.Current.Text(written);
        sources.SetUp(PaymentsTeam, new TeamSetup(new ContractSource(OrderRepository, new ContractFilePattern(File)), new DeliveryPlan(DeliveryChannel.Zip, null)));
        sources.Bind(PaymentsTeam, new RepositoryScope(Forge.GitHub, "payments/*"));
        sources.Allow(PaymentsTeam, OrderRepository);
        sources.Commit(Location, current, Outline(written));
        sources.Shape(current, Variant.Current.Shape(written));
        auditContracts.Audit(PaymentsTeam);
    }

    private void Proposes(Variant variant)
    {
        var proposed = variant.Text(version);
        sources.Revise(current, proposed);
        sources.Shape(proposed, variant.Shape(version));
    }

    /// <summary>What the audit reads of Order API: the creation of an order declares no client error response, so its correction adds one.</summary>
    private static ContractOutline Outline(string version)
    {
        var create = Site.Operation(new OperationKey("POST /orders"));
        var read = Site.Operation(new OperationKey("GET /orders/{orderId}"));
        var operations = new OperationOutlines(
        [
            new OperationOutline(Foundry.Domain.Contract.Location.Of(create, 8), new DeclaredResponses([new("201", ResponseBody.WithExample)])),
            new OperationOutline(
                Foundry.Domain.Contract.Location.Of(read, 25),
                new DeclaredResponses([new("200", ResponseBody.WithExample), new("404", ResponseBody.None)])),
        ]);
        return new ContractOutline(ApiIdentity.Of("Order API", version), new OutlineBody(operations, new ContractTerms(new Foundry.Domain.Contract.ContractReferences([], []), new PropertyNames([]))));
    }

    private static string Value(DataTableRow row, string column) => row.TryGetValue(column, out var value) ? value : string.Empty;

    private static string[] Row(ProposedCompatibilityChange change) =>
        [change.Operation, change.Part, string.Join('.', change.Location), change.Kind, change.Value, change.Verdict];

    /// <summary>Every team holds its repository as the primary source.</summary>
    private sealed class GitIsPrimary : ITeamContractSourcesGateway
    {
        public ValueTask<global::Foundry.Domain.SharedKernel.PrimarySource> PrimarySourceAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(PrimarySource(teamSpaceId));

        public PrimarySource PrimarySource(TeamSpaceId teamSpaceId) => Foundry.Domain.SharedKernel.PrimarySource.Git;
    }

    private sealed class NoAuditRuleChoices : ITeamAuditRulesGateway
    {
        public ValueTask<AuditRuleChoices?> ReadAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Read(teamSpaceId));

        public AuditRuleChoices? Read(TeamSpaceId teamSpaceId) => null;
    }

    private sealed class EnglishLanguages : IPullRequestLanguagesGateway
    {
        public ValueTask<Language> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Of(teamSpaceId));

        public Language Of(TeamSpaceId teamSpaceId) => Language.English;
    }

    /// <summary>The words of the pull request: what it says of the compatibility.</summary>
    private sealed class CompatibilityWording : IContractCorrectionWording
    {
        public string Title(Language language, string path) => "foundry: correct " + path;

        public string Body(Language language, string author, ContractCorrectionDraft correction, ProposedCompatibility compatibility) =>
            compatibility.Compatibility + " by " + compatibility.Algorithm + ", " + compatibility.CurrentVersion + " → " + compatibility.SuggestedVersion;
    }
}
