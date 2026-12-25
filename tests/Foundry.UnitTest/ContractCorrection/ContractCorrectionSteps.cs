using Foundry.UnitTest.ApiAssignments;
using Foundry.UnitTest.Authorization;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design;
using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.Design;
// Bindings of contract-correction.feature: the scenarios audit the contracts of payments-team with AuditContractsUseCase,
// then enter through PreviewContractCorrectionUseCase of Proposal and decision, wired to Contract governance's
// ContractCorrectionAnswers and ContractCompatibilities, Test design's retrieval of the team's contract and Team
// context's published queries as a composition root wires them; every gateway is the in-memory CorrectionSources (the forge
// included) and the journal is the in-memory InMemoryContractChangeJournal. The scenarios that open the pull request of the
// correction enter through OpenContractCorrectionPullRequestUseCase.
using Foundry.Infrastructure.Proposals;
using Foundry.UnitTest.NominalExamples;
using System.Diagnostics.CodeAnalysis;
using Foundry.Application.ContractAudits;
using Foundry.Application.Proposal;
using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.UnitTest.ContractAudits;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.DeliveryPreview;
using Foundry.UnitTest.Proposal;
using Foundry.UnitTest.TeamContext;
using Reqnroll;
using static Foundry.UnitTest.ContractCorrection.CorrectedContracts;
using DiffLine = Foundry.Application.Proposal.DeliveryPreviewViewModel.DiffLine;
using LineKind = Foundry.Application.Proposal.DeliveryPreviewViewModel.LineKind;

namespace Foundry.UnitTest.ContractCorrection;

[Binding]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class ContractCorrectionSteps
{
    private const string File = "openapi.yaml";

    /// <summary>
    /// A schema whose example tokens are the contract's own: a jwt.io sample and AWS's documentation key, a
    /// <c>password</c> property on its own line.
    /// </summary>
    private const string Login = """

          Login:
            type: object
            properties:
              password:
                type: string
              token:
                type: string
                example: eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiIxMjM0NTY3ODkwIn0.SflKxwRJSMeKKF2QT4fwpMeJf36POk6yJV_adQssw5c
              accessKey:
                type: string
                example: AKIAIOSFODNN7EXAMPLE
        """;

    private static readonly TeamSpaceId PaymentsTeam = new("payments-team");
    private static readonly TeamSpaceId ClaimsTeam = new("claims-team");
    private static readonly RepositoryName OrderRepository = new(Forge.GitHub, "payments/order-api");
    private static readonly ContractLocation Location = ContractLocation.Of(Forge.GitHub, OrderRepository.Value, "main", File);
    private static readonly Reviewer Ines = new("ines");
    private static readonly Reviewer Karim = new("karim");

    private readonly CorrectionSources sources = new();
    private AuditContractsUseCase auditContracts;
    private PreviewContractCorrectionUseCase preview;
    private readonly InMemoryContractChangeJournal journal = new();
    private OpenContractCorrectionPullRequestUseCase openPullRequest;
    private RetrieveOpenedContractCorrectionUseCase retrieveOpened;
    private readonly ScriptedDeliveryChecks deliveryChecks = new();
    private DeliveryCandidate? checkedCandidate;
    private string original = string.Empty;
    private ContractCorrectionPreviewViewModel? previewed;
    private OpenedPullRequest? opened;
    private IReadOnlyList<RepositoryName>? readBeforeKarim;
    private Exception? refusal;

    private readonly UserRefusal refusedUser;
    private SignedInUser user = SignedInUser.MemberOf(PaymentsTeam.Value, "claims-team");

    public ContractCorrectionSteps(UserRefusal refusedUser)
    {
        this.refusedUser = refusedUser;
        Wire();
    }

    /// <summary>The use cases, wired as the composition root wires them, for the user signed in.</summary>
    [MemberNotNull(nameof(auditContracts), nameof(preview), nameof(openPullRequest), nameof(retrieveOpened))]
    private void Wire()
    {
        var ownership = new OwnedApis(sources, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources)), new InMemoryContractReader(), Assigned.Nothing);
        var declaredFiles = new TeamSpaceContracts(sources);
        var owned = new OwnedAuditSourceReader(
            sources,
            new OwnedApisOfDesign(ownership),
            new TeamDeclaredRepositories(declaredFiles),
            new TeamPrimarySources(new TeamSpacePrimarySources(new GitIsPrimary())));
        var choices = new TeamAuditRuleChoices(new TeamSpaceAuditRules(new NoAuditRuleChoices()));
        auditContracts = new AuditContractsUseCase(new AuditContractSourceReader(owned, new DesignTeamContracts(new TeamContractsOfDesign(new TeamContractSourcesReader(ownership, sources, new TeamDeclaredContractFiles(declaredFiles), sources, sources, sources))), sources, choices), new StoppedClock(), sources, sources, Contributor.OfTheTeam);
        var correctContract = new ContractCorrectionAnswers(
            owned,
            new DesignImportedContractTexts(new ImportedContractTextsOfDesign(sources)),
            new DesignTeamContracts(new TeamContractsOfDesign(new TeamContractSourcesReader(ownership, sources,
                    new TeamDeclaredContractFiles(declaredFiles), sources, sources, sources))),
            sources,
            sources);
        preview = new PreviewContractCorrectionUseCase(
            new GovernedCorrections(correctContract),
            new ContractChangeSources(new GovernedCompatibility(new ContractCompatibilities(sources)), AdminBindings.DeclaredAndBound(sources), new EnglishLanguages(), new RecordingChecks(this), user),
            new PlainWording());
        openPullRequest = new OpenContractCorrectionPullRequestUseCase(
            new GovernedCorrections(correctContract),
            new ContractChangeSources(new GovernedCompatibility(new ContractCompatibilities(sources)), AdminBindings.DeclaredAndBound(sources), new EnglishLanguages(), new RecordingChecks(this), user),
            new PlainWording(),
            sources,
            new ContractChangeJournal(journal, new FixedDecisionClock(), TraceDoubles.SilentContractChangeLog(), new PublishedEvents()));
        retrieveOpened = new RetrieveOpenedContractCorrectionUseCase(new ContractChangeOpenings(journal));
    }

    [Given(@"^Order API 1\.3 dans « openapi\.yaml » du dépôt payments/order-api de payments-team, dont seule la ligne 24 référence « #/components/schemas/Adress » alors que le contrat déclare « Address »$")]
    public void AContractWhoseReferenceOnlyIsWrong() => InTheRepository(WithTheReferenceOnly(), Outline(0, Adress, true));

    [Given(@"^Order API 1\.3 dans « openapi\.yaml » du dépôt payments/order-api de payments-team, commentée, dont la création de commande ne déclare aucune réponse 4xx$")]
    public void ACommentedContractWithoutErrorResponse() => InTheRepository(WithoutErrorResponse(), Outline(0, Address, false));

    [Given(@"^Order API 1\.3 dans « openapi\.yaml » du dépôt payments/order-api de payments-team, avec son extension x-microcks-operation, ses quatre \$ref vers common\.yaml, la référence mal orthographiée et la création de commande sans réponse 4xx$")]
    public void TheReferenceContract() => InTheRepository(WithBothDefects(), Outline(0, Adress, false));

    [Given(@"^Order API 1\.3 dans « openapi\.yaml » du dépôt payments/order-api de payments-team, avec la référence mal orthographiée, la création de commande sans réponse 4xx et un schéma Login dont la propriété « password » montre en exemple un jeton JWT et une clé AWS de documentation$")]
    public void AContractWithExampleTokens()
    {
        InTheRepository(WithBothDefects().TrimEnd() + Login, Outline(0, Adress, false));
        sources.Revise(original, Corrected().TrimEnd() + Login);
    }

    [Given(@"^Order API 1\.3 importée dans Microcks, dont la référence « #/components/schemas/Parcel » ne ressemble à aucun schéma déclaré, avec un exemple absent et un nommage incohérent$")]
    public void AMicrocksContractFoundryCannotFullyCorrect()
    {
        original = ParcelApi;
        sources.ImportApi(OrderApi, "Order API-1.3.yaml", original, Parcel());
        sources.Revise(original, original + " (400 ajoutée)");
    }

    [Given(@"^Order API 1\.3 importée dans Microcks, avec la référence mal orthographiée$")]
    public void TheReferenceContractInMicrocks()
    {
        original = WithBothDefects();
        sources.ImportApi(OrderApi, "Order API-1.3.yaml", original, Outline(0, Adress, false));
        sources.Revise(original, Corrected());
    }

    [Given(@"^l'audit des contrats de payments-team$")]
    public async Task TheAuditOfPaymentsTeam()
    {
        await auditContracts.AuditAsync(PaymentsTeam, TestContext.Current.CancellationToken);
    }

    [Given(@"^deux lignes ajoutées en tête de « openapi.yaml » depuis l'audit$")]
    public void TwoLinesAddedSinceTheAudit() => sources.Commit(Location, Shifted(), Outline(2, Adress, false));

    [Given(@"^la configuration de payments-team qui n'autorise plus le dépôt payments/order-api$")]
    public void TheRepositoryIsNoLongerAllowed() => sources.Disallow(PaymentsTeam);

    [Given(@"^« openapi.yaml » supprimé du dépôt depuis l'audit$")]
    public void TheFileIsDeletedSinceTheAudit()
    {
        sources.Delete(Location);
    }

    [Given(@"^Microcks qui liste encore Order API 1\.3 mais ne livre plus son contrat depuis l'audit$")]
    public void MicrocksNoLongerDeliversTheContract() => sources.WithholdContracts();

    [When(@"^Inès demande la correction de « (.*)»$")]
    public async Task InesAsksForTheCorrectionOf(string contract)
    {
        try
        {
            previewed = await preview.PreviewAsync(new PreviewContractCorrectionQuery(PaymentsTeam, contract.Trim(), Ines), TestContext.Current.CancellationToken);
        }
        catch (Exception refused)
        {
            refusal = refused;
        }
    }

    [Given(@"^Inès a prévisualisé la correction de « (.*)»$")]
    public async Task InesPreviewedTheCorrectionOf(string contract) => await InesAsksForTheCorrectionOf(contract);

    [Given(@"^une ligne ajoutée à la fin de « openapi.yaml » depuis la prévisualisation$")]
    public async Task ALineAddedSinceThePreview()
    {
        var edited = WithBothDefects() + "# reviewed on main\n";
        sources.Commit(Location, edited, Outline(0, Adress, false));
        sources.Revise(edited, Corrected() + "# reviewed on main\n");
    }

    [When(@"^Inès ouvre la pull request de la correction de « (.*)»$")]
    public async Task InesOpensThePullRequestOf(string contract)
    {
        await InesAsksForTheCorrectionOf(contract);
        await InesOpensThePullRequestSheReviewed();
    }

    [When(@"^Inès ouvre la pull request qu'elle a prévisualisée$")]
    public async Task InesOpensThePullRequestSheReviewed()
    {
        try
        {
            var correction = new ContractCorrectionId(Previewed.Contract, Previewed.Digest);
            await openPullRequest.HandleAsync(new OpenContractCorrectionPullRequestCommand(PaymentsTeam, correction, Ines), TestContext.Current.CancellationToken);
            opened = await retrieveOpened.HandleAsync(new RetrieveOpenedContractCorrectionQuery(PaymentsTeam, correction), TestContext.Current.CancellationToken);
        }
        catch (Exception refused)
        {
            refusal = refused;
        }
    }

    [When(@"^Karim, Lecteur de payments-team, ouvre la pull request que Inès a prévisualisée$")]
    public async Task AReaderOpensThePullRequest()
    {
        user = SignedInUser.ReaderOf(PaymentsTeam.Value);
        Wire();
        refusedUser.Refused = await Record.ExceptionAsync(() => openPullRequest.HandleAsync(
            new OpenContractCorrectionPullRequestCommand(PaymentsTeam, new ContractCorrectionId(Previewed.Contract, Previewed.Digest), new Reviewer("karim")), TestContext.Current.CancellationToken));
    }

    [Then(@"^aucun changement de contrat n'est tracé$")]
    public void NothingIsTraced() => Assert.Empty(journal.Deliveries(PaymentsTeam));

    [When(@"^Léa, Contributrice de checkout-team, demande la correction de « (.*)» de payments-team$")]
    public async Task AStrangerPreviews(string contract)
    {
        user = SignedInUser.MemberOf("checkout-team");
        Wire();
        refusedUser.Refused = await Record.ExceptionAsync(() =>
            preview.PreviewAsync(new PreviewContractCorrectionQuery(PaymentsTeam, contract.Trim(), new Reviewer("lea")), TestContext.Current.CancellationToken).AsTask());
    }

    [When(@"^Karim de claims-team demande la correction de « (.*)»$")]
    public async Task KarimAsksForTheCorrectionOf(string contract)
    {
        readBeforeKarim = sources.RepositoriesRead();
        refusal = await Assert.ThrowsAnyAsync<Exception>(() => preview.PreviewAsync(new PreviewContractCorrectionQuery(ClaimsTeam, contract.Trim(), Karim), TestContext.Current.CancellationToken).AsTask());
    }

    [Then(@"^le constat « audit\.references v1 » est corrigé en « #/components/schemas/Address » à la ligne 24$")]
    public void TheReferenceIsCorrectedAtItsLine()
    {
        var correction = CorrectionOf("audit.references v1");
        Assert.Equal<object>(["corrected", Address, ReferenceLine], [correction.Outcome, correction.Correction, correction.Line]);
        var edits = Assert.Single(sources.Edits());
        Assert.Equal<IContractEdit>([new ReferenceReplacement(new Reference(Adress, Foundry.Domain.Contract.Location.Of(PostOrders, ReferenceLine)), Address)], edits);
    }

    [Then(@"^la prévisualisation ne modifie que la ligne 24 : 1 ligne retirée, 1 ligne ajoutée, les 76 autres identiques$")]
    public void ThePreviewChangesLine24Only()
    {
        Assert.Equal([1, 1, 76], [Previewed.RemovedLines, Previewed.AddedLines, Unchanged().Count]);
        var removed = FirstIndexOf(LineKind.Removed);
        Assert.Equal(ReferenceLine - 1, removed);
        var line = PlainText.Lines(original)[removed];
        Assert.Equal(
            [new DiffLine(LineKind.Removed, line), new DiffLine(LineKind.Added, line.Replace(Adress, Address, StringComparison.Ordinal))],
            Previewed.Diff.Skip(removed).Take(2));
        Assert.True(Previewed.Deliverable);
        Assert.Matches("^foundry/openapi-[0-9a-f]{8}$", Previewed.Branch);
    }

    [Then(@"^le constat « audit\.error-responses v1 » est corrigé en « 400 » à l'opération « POST /orders »$")]
    public void TheErrorResponseIsAdded()
    {
        var correction = CorrectionOf("audit.error-responses v1");
        Assert.Equal(["corrected", "400", "POST /orders"], [correction.Outcome, correction.Correction, correction.Site]);
        var edits = Assert.Single(sources.Edits());
        Assert.Equal<IContractEdit>([new ResponseAddition(Foundry.Domain.Contract.Location.Of(PostOrders, PostLine), AddedResponse.BadRequest)], edits);
    }

    [Then(@"^la prévisualisation ajoute 2 lignes après la ligne 36 et n'en retire aucune$")]
    public void ThePreviewAddsTwoLinesAfterLine36()
    {
        Assert.Equal([0, 2], [Previewed.RemovedLines, Previewed.AddedLines]);
        Assert.Equal(LastResponseLine, FirstIndexOf(LineKind.Added));
        Assert.Equal(PlainText.Lines(original), Unchanged());
    }

    [Then(@"^chaque commentaire du contrat d'origine est présent à l'identique dans le contrat corrigé$")]
    public void EveryCommentIsKept()
    {
        var comments = PlainText.Lines(original).Where(IsComment).ToList();
        Assert.Equal(6, comments.Count);
        Assert.Equal(comments, Unchanged().Where(IsComment));
        Assert.Contains("$ref: '" + Address + "' # where the parcel goes", Previewed.Revised, StringComparison.Ordinal);
    }

    [Then(@"^les (\d+) constats sont corrigés$")]
    public void TheFindingsAreCorrected(int count)
    {
        Assert.Equal(count, Previewed.Corrected);
        Assert.Equal(count, Previewed.Corrections.Count);
    }

    [Then(@"^les lignes de l'extension x-microcks-operation et des quatre \$ref vers common.yaml sont inchangées dans la prévisualisation$")]
    public void ExtensionsAndExternalReferencesAreUnchanged()
    {
        var kept = PlainText.Lines(original)
            .Where(line => line.Contains("x-microcks", StringComparison.Ordinal) || line.Contains("delay: 200", StringComparison.Ordinal) || line.Contains("common.yaml#", StringComparison.Ordinal))
            .ToList();
        Assert.Equal(6, kept.Count);
        Assert.Equal(kept, Unchanged().Where(kept.Contains));
        Assert.All(Previewed.Diff.Where(line => line.Kind != LineKind.Unchanged), line => Assert.DoesNotContain(line.Text, kept));
        Assert.Equal(Corrected(), Previewed.Revised);
    }

    [Then(@"^chaque constat a cette issue :$")]
    public void EachFindingHasThisOutcome(DataTable table)
    {
        Assert.Equal(
            table.Rows.Select(row => new[] { row["règle"], row["raison"] }),
            Previewed.Corrections.Select(correction => new[] { correction.Citation, correction.Outcome }));
        Assert.False(Previewed.Deliverable);
    }

    [Then(@"^chaque constat montre cette correction :$")]
    public void EachFindingShowsThisCorrection(DataTable table)
    {
        Assert.Equal(
            table.Rows.Select(row => new[] { row["règle"], row["correction"] }),
            Previewed.Corrections.Select(correction => new[] { correction.Citation, correction.Correction }));
    }

    [Then(@"^les constats « audit\.references v1 » et « audit\.error-responses v1 » ne sont pas corrigés : le contrat a changé depuis l'audit$")]
    public void TheFindingsOfAChangedContractAreNotCorrected()
    {
        Assert.Equal(["contract-changed", "contract-changed"], Previewed.Corrections.Select(correction => correction.Outcome));
        Assert.Equal<object>([0, 0, false], [Previewed.AddedLines, Previewed.RemovedLines, Previewed.Deliverable]);
        Assert.Equal(string.Empty, Previewed.Branch);
    }

    [Then(@"^la correction est refusée : aucun audit de « git:openapi.yaml » pour claims-team$")]
    public void TheCorrectionOfAnotherTeamIsRefused()
    {
        Assert.Equal("git:" + File, Assert.IsType<ContractAuditNotFoundException>(refusal).Contract);
    }

    [Then(@"^Karim n'a jamais lu le dépôt payments/order-api$")]
    public void KarimNeverReadTheRepository()
    {
        Assert.Equal(readBeforeKarim, sources.RepositoriesRead());
    }

    [Then(@"^la correction est refusée : Microcks est indisponible$")]
    public void TheCorrectionIsRefusedAsMicrocksUnavailable() => Assert.IsType<ImportedContractsUnavailableException>(refusal);

    [Then(@"^la correction est refusée : « git:openapi.yaml » n'est plus dans sa source$")]
    public void TheCorrectionOfADeletedContractIsRefused()
    {
        Assert.Equal("git:" + File, Assert.IsType<ContractNoLongerFoundException>(refusal).Contract);
    }

    [Then(@"^la prévisualisation montre les (\d+) contrôles de livraison passés, dans l'ordre du catalogue$")]
    public void TheChecksPassed(int count)
    {
        Assert.Equal(
            ["openapi-valid", "api-examples-v1alpha1", "operation-keys", "bodies-conform", "arazzo-1.1", "no-secret", "ai-file-flagged"],
            Previewed.Checks.Checks.Select(check => check.Check));
        Assert.Equal([count, 0], [Previewed.Checks.Checks.Count(check => check.Outcome == "passed"), Previewed.Checks.Checks.Sum(check => check.Findings.Count)]);
        Assert.True(Previewed.Checks.Deliverable);
    }

    [Then(@"^les contrôles ont lu « openapi.yaml » corrigé comme contrat, aucun fichier d'exemples, et le titre et la description de la pull request$")]
    public void TheChecksReadTheCorrectedContract()
    {
        var candidate = checkedCandidate!;
        Assert.Empty(candidate.Files().Paths());
        Assert.Equal("openapi", candidate.Proposed().Subject.FileStem.Value);
        Assert.Equal([File, Previewed.Revised], [candidate.Contract!.Path.Value, candidate.Contract.Content.Value]);
        Assert.Equal(
            [Previewed.Title, Previewed.Body],
            [candidate.Content.Description.Title.Value, candidate.Content.Description.Body.Value]);
    }

    [Given(@"^un contrat corrigé que le contrôle « OpenAPI valide » refuse$")]
    public void ACorrectedContractTheOpenApiCheckRefuses() =>
        deliveryChecks.Finds(DeliveryCheck.OpenapiValid, new CheckFinding(FindingReason.OpenApiInvalid, File, "paths./orders.post: responses missing"));

    [Then(@"^le journal de payments-team garde l'ouverture de la pull request (.*) par Inès pour « (.*)»$")]
    public void TheJournalKeepsTheOpening(string address, string file)
    {
        var entry = Assert.Single(journal.Deliveries(PaymentsTeam));
        Assert.Equal(
            ["correction", address.Trim(), "ines", file.Trim()],
            [entry.Changed.Change.Text(), entry.Delivered.Address.Value, entry.Delivered.Stamp.Reviewer.Name, entry.Changed.File.Value]);
    }

    [Then(@"^le journal de payments-team ne garde aucune ouverture de pull request$")]
    public void TheJournalKeepsNoOpening() => Assert.Empty(journal.Deliveries(PaymentsTeam));

    [Then(@"^la forge reçoit, sur la branche main de payments/order-api, le seul fichier « openapi.yaml » corrigé, sur la branche de la prévisualisation$")]
    public async Task TheForgeReceivesTheCorrectedFile()
    {
        var delivery = Assert.Single(sources.Opened());
        Assert.Equal(RepositoryBranch.Of(Forge.GitHub, OrderRepository.Value, "main"), delivery.Base());
        Assert.Equal([new ProposedFile(File, Corrected())], delivery.Files());
        await InesAsksForTheCorrectionOf("git:" + File);
        Assert.Equal(Previewed.Branch, delivery.Branch().Value);
        Assert.Equal(Previewed.Title, delivery.Description().Title.Value);
        Assert.Equal(["https://github.com/payments/order-api/pull/1", delivery.Branch().Value], [opened!.Address.ToString(), opened.Branch.Value]);
    }

    [Then(@"^la forge n'écrit que si main contient encore « openapi.yaml » tel que Foundry l'a lu$")]
    public void TheForgeExpectsTheContractAsRead() =>
        Assert.Equal<BaseFile>([new BaseFile(File, BlobId.Of(original))], sources.Opened()[0].Expected());

    [Then(@"^la pull request est refusée : le contrat n'est pas dans le dépôt de l'équipe$")]
    public void ThePullRequestIsRefusedOutsideTheRepository() =>
        Assert.Equal("microcks:Order API-1.3.yaml", Assert.IsType<ContractNotInRepositoryException>(refusal).Contract);

    [Then(@"^la prévisualisation de « microcks:Order API-1.3.yaml » ne peut pas être livrée$")]
    public async Task TheMicrocksPreviewIsNotDeliverable()
    {
        await InesAsksForTheCorrectionOf("microcks:Order API-1.3.yaml");
        Assert.Equal<object>([2L, false, "microcks", string.Empty], [Previewed.Corrected, Previewed.Deliverable, Previewed.Source, Previewed.Target.Repository]);
        Assert.Equal(Corrected(), Previewed.Revised);
    }

    [Then(@"^la prévisualisation de « git:openapi.yaml » corrige ses constats mais ne peut pas être livrée$")]
    public async Task TheRepositoryPreviewIsNotDeliverable()
    {
        await InesAsksForTheCorrectionOf("git:openapi.yaml");
        Assert.Equal<object>([2L, false, "payments/order-api"], [Previewed.Corrected, Previewed.Deliverable, Previewed.Target.Repository]);
    }

    [Then(@"^la pull request est refusée : la correction a changé depuis sa prévisualisation$")]
    public void ThePullRequestOfAnOutdatedPreviewIsRefused() =>
        Assert.Equal("git:openapi.yaml", Assert.IsType<ContractCorrectionOutdatedException>(refusal).Contract);

    [Then(@"^la forge n'a rien reçu$")]
    public void TheForgeReceivedNothing() => Assert.Empty(sources.Opened());

    [Then(@"^la pull request est refusée : Foundry n'atteint pas la branche main de payments/order-api$")]
    public void ThePullRequestIsRefusedOnARepositoryNotAllowed() =>
        Assert.Equal(RepositoryBranch.Of(Forge.GitHub, OrderRepository.Value, "main"), Assert.IsType<ForgeRepositoryNotFoundException>(refusal).Base);

    [Then(@"^la prévisualisation montre le contrôle « (\S+) » en échec et ne peut pas être livrée$")]
    public void ThePreviewShowsTheFailedCheck(string check)
    {
        Assert.Equal([check], Previewed.Checks.Checks.Where(verdict => verdict.Outcome == "failed").Select(verdict => verdict.Check));
        Assert.False(Previewed.Checks.Deliverable);
    }

    [Then(@"^la pull request est refusée : le contrôle « (\S+) » est en échec$")]
    public void ThePullRequestIsRefusedOnAFailedCheck(string check) =>
        Assert.Equal([check], Assert.IsType<DeliveryBlockedException>(refusal).Failed().Select(result => result.Check.Code()));

    private ContractCorrectionPreviewViewModel Previewed => previewed ?? throw new InvalidOperationException("No preview was asked for");

    private void InTheRepository(string content, ContractOutline outline)
    {
        original = content;
        sources.SetUp(PaymentsTeam, new TeamSetup(new ContractSource(OrderRepository, new ContractFilePattern(File)), new DeliveryPlan(DeliveryChannel.Zip, null)));
        sources.Bind(PaymentsTeam, new RepositoryScope(Forge.GitHub, "payments/*"));
        sources.Allow(PaymentsTeam, OrderRepository);
        sources.Commit(Location, content, outline);
        sources.Revise(content, Corrected());
    }

    private CorrectionFinding CorrectionOf(string citation) =>
        Previewed.Corrections.First(correction => correction.Citation == citation);

    private List<string> Unchanged() =>
        [.. Previewed.Diff.Where(line => line.Kind == LineKind.Unchanged).Select(line => line.Text)];

    private int FirstIndexOf(LineKind kind) =>
        Enumerable.Range(0, Previewed.Diff.Count).Where(index => Previewed.Diff[index].Kind == kind).DefaultIfEmpty(-1).First();

    private static bool IsComment(string line) => line.Contains('#', StringComparison.Ordinal) && !line.Contains("$ref", StringComparison.Ordinal);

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
            ValueTask.FromResult(Language.English);
    }

    /// <summary>The words of the pull request, as the entry point's message files give them.</summary>
    private sealed class PlainWording : IContractCorrectionWording
    {
        public string Title(Language language, string path) => "foundry: correct " + path;

        public string Body(Language language, string author, ContractCorrectionDraft correction, ProposedCompatibility compatibility) =>
            correction.Corrected() + " findings corrected for " + author;
    }

    /// <summary>The checks of the delivery: scripted by the scenario, and what they read is kept for the step that asks.</summary>
    private sealed class RecordingChecks(ContractCorrectionSteps steps) : IAsyncDeliveryChecks
    {
        public CheckReport Check(DeliveryCandidate candidate)
        {
            steps.checkedCandidate = candidate;
            return steps.deliveryChecks.Check(candidate);
        }
    }
}
