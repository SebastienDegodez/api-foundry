using Foundry.UnitTest.Authorization;
// Bindings of delivery-preview.feature: every scenario enters through the use cases of Proposal and decision
// (PreviewDelivery, ApproveProposal, CheckDelivery, PreparePullRequestDescription, EditPullRequestDescription,
// DownloadExamplesArchive), with an in-memory proposal store, a recording unit of work and archive writer, and the
// scripted double of the gateway IDeliveryChecks. The real checks are proven on reference invalid files by the parsed
// delivery checks tests and end to end by the entry point.
using Foundry.Application.Proposal.Published;
using System.Diagnostics.CodeAnalysis;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.NominalExamples;
using Reqnroll;
using Foundry.Infrastructure.Design;

namespace Foundry.UnitTest.DeliveryPreview;

[Binding]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class DeliveryPreviewSteps
{
    private const string ExamplesFile = "examples/api-pastry-2.0.examples.yaml";

    private static readonly ProposalId Proposal = new("proposal-21");
    private static readonly TeamSpaceId Payments = new("payments-team");

    private static readonly SubmittedFile PastryContract = new("api-pastry-2.0.yaml",
        "openapi: 3.0.3\ninfo:\n  title: API Pastry\n  version: \"2.0\"\npaths: {}\n");

    private static readonly Dictionary<string, DeliveryCheck> Checks = new()
    {
        ["OpenAPI valide"] = DeliveryCheck.OpenapiValid,
        ["APIExamples valides contre v1alpha1"] = DeliveryCheck.ApiExamplesValid,
        ["clés d'opération conformes"] = DeliveryCheck.OperationKeysConform,
        ["absence de secret"] = DeliveryCheck.NoSecret,
        ["fichier IA signalé"] = DeliveryCheck.AiFileFlagged,
    };

    private static readonly Dictionary<string, Severity> Severities = new()
    {
        ["cassant"] = Severity.Breaking,
        ["Cassant"] = Severity.Breaking,
        ["compatible"] = Severity.Compatible,
        ["Compatible"] = Severity.Compatible,
    };

    private static readonly Dictionary<Severity, string> SeverityTexts = new()
    {
        [Severity.Breaking] = "breaking",
        [Severity.Compatible] = "compatible",
    };

    private readonly InMemoryProposalRepository proposals = new();
    private readonly List<string> committed = [];
    private readonly List<string> packed = [];
    private readonly ScriptedDeliveryChecks checks = new();
    private readonly SubmitProposalUseCase submitProposal;
    private readonly AcceptItemUseCase acceptItem;
    private readonly ApproveProposalUseCase approveProposal;
    private readonly PreviewDeliveryUseCase previewDelivery;
    private readonly CheckDeliveryUseCase checkDelivery;
    private readonly PreparePullRequestDescriptionUseCase prepareDescription;
    private readonly EditPullRequestDescriptionUseCase editDescription;
    private readonly RetrieveProposalUseCase retrieveProposal;
    private readonly DownloadExamplesArchiveUseCase downloadArchive;

    private List<string> fileLines = [];
    private List<ReviewItemDraft> drafts = [];
    private DeliveryPreviewViewModel? preview;
    private DeliveryBlockedException? refusal;
    private PullRequestDescription? description;
    private int commitsBeforePreview;

    public DeliveryPreviewSteps()
    {
        RecordingUnitOfWork unitOfWork = new(proposals, committed);
        submitProposal = new SubmitProposalUseCase(unitOfWork, Contributor.OfTheTeam);
        acceptItem = new AcceptItemUseCase(proposals.ToChange(), unitOfWork, new InMemoryDecisionJournal(), new FixedDecisionClock());
        // payments-team writes its pull requests in French (prLanguage: fr).
        var gate = DeliveryGates.Sources(DeliveryGates.KeepFiles, Language.French, checks);
        approveProposal = new ApproveProposalUseCase(proposals.ToChange(), unitOfWork, gate);
        retrieveProposal = new RetrieveProposalUseCase(proposals, Contributor.OfTheTeam);
        downloadArchive = new DownloadExamplesArchiveUseCase(proposals, new RecordingArchiveWriter(packed), Contributor.OfTheTeam);
        previewDelivery = new PreviewDeliveryUseCase(proposals, gate, Contributor.OfTheTeam);
        checkDelivery = new CheckDeliveryUseCase(proposals, gate, Contributor.OfTheTeam);
        prepareDescription = new PreparePullRequestDescriptionUseCase(proposals, DeliveryGates.Sources(new French()), Contributor.OfTheTeam);
        editDescription = new EditPullRequestDescriptionUseCase(proposals.ToChange(), unitOfWork);
    }

    // S1_Claire voit les fichiers, le diff, la raison et l'algorithme de chaque changement
    [Given(@"^une génération terminée pour « ([^»]+) » qui ajoute le fichier « ([^»]+) » de (\d+) lignes avec les exemples :$")]
    public async Task AFinishedGeneration(string api, string path, int lineCount, DataTable examples)
    {
        fileLines = [.. Enumerable.Range(1, lineCount).Select(line => "# ligne " + line + " de " + api)];
        drafts = [.. examples.Rows.Select(row => new ReviewItemDraft(new OperationKey(row["opération"]), row["exemple"],
            row["technique"], Algorithm(row["algorithme"])))];
        await Submit(path, string.Join("\n", fileLines) + "\n");
    }

    [When(@"Claire ouvre la prévisualisation")]
    public async Task ClaireOpensThePreview() => preview = await previewDelivery.HandleAsync(new PreviewDeliveryQuery(Proposal, Payments), TestContext.Current.CancellationToken);

    [Then(@"^elle voit le fichier « ([^»]+) » avec (\d+) lignes ajoutées et (\d+) ligne retirée$")]
    public void SheSeesTheFile(string path, int added, int removed)
    {
        Assert.NotNull(preview);
        Assert.Equal([path], preview.Files.Select(file => file.Path));
        Assert.Equal(added, preview.Files[0].AddedLines);
        Assert.Equal(removed, preview.Files[0].RemovedLines);
    }

    [Then(@"^le diff du fichier sélectionné montre ses (\d+) lignes ajoutées$")]
    public void TheDiffShowsItsAddedLines(int added)
    {
        Assert.NotNull(preview);
        var diff = preview.Files[0].Diff;
        Assert.Equal(added, diff.Count);
        Assert.All(diff, line => Assert.Equal(DeliveryPreviewViewModel.LineKind.Added, line.Kind));
        Assert.Equal(fileLines, diff.Select(line => line.Text));
    }

    [Then(@"^chaque changement montre sa raison et l'algorithme qui l'a produit avec sa version :$")]
    public void EachChangeShowsItsReasonAndAlgorithm(DataTable changes)
    {
        Assert.NotNull(preview);
        var expected = changes.Rows.Select(row => row["opération"] + " · " + row["exemple"] + " · " + row["raison"] + " · " + row["algorithme"]);
        Assert.Equal(expected, preview.Changes.Select(change => change.Item.Operation.Value + " · " + change.Item.ItemName.Value + " · "
            + change.Reason + " · " + (change.Algorithm?.Text() ?? "—")));
    }

    // S2_Claire est bloquée quand un fichier APIExamples contient une propriété inconnue
    [Given(@"^une proposition relue dont le fichier APIExamples « ([^»]+) » contient la propriété inconnue « ([^»]+) » à sa racine$")]
    public async Task AReviewedProposalWithAnUnknownProperty(string path, string property)
    {
        var content = "apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\n" + property
            + ": relu par Claire\nmetadata:\n  name: API Pastry\n  version: \"2.0\"\noperations: {}\n";
        // The schema check of the real gateway reports the property it does not know.
        checks.Finds(DeliveryCheck.ApiExamplesValid, new CheckFinding(FindingReason.UnknownProperty, path, property));
        drafts = [new ReviewItemDraft(new OperationKey("GET /pastry"), "nominal", "nominal")];
        await Submit(path, content);
        await AcceptEveryItem();
    }

    [When(@"Claire tente de livrer")]
    public async Task ClaireTriesToDeliver()
    {
        try
        {
            await approveProposal.HandleAsync(new ApproveProposalCommand(Proposal, Payments), TestContext.Current.CancellationToken);
        }
        catch (DeliveryBlockedException blocked)
        {
            refusal = blocked;
        }
    }

    [Then(@"^le contrôle en échec « ([^»]+) » est nommé avec la propriété fautive « ([^»]+) »$")]
    public async Task TheFailedCheckIsNamedWithTheProperty(string check, string property)
    {
        Assert.NotNull(refusal);
        Assert.Equal([Checks[check]], refusal.Failed().Select(result => result.Check));
        Assert.Equal([property], refusal.Failed()[0].Findings.Select(finding => finding.Detail()));
        var verdict = await checkDelivery.HandleAsync(new CheckDeliveryQuery(Proposal.Value, Payments), TestContext.Current.CancellationToken);
        var failed = verdict.Checks.Where(result => result.Outcome == "failed").ToList();
        Assert.Equal([Checks[check].Code()], failed.Select(result => result.Check));
        Assert.Equal([new CheckIssue("UnknownProperty", ExamplesFile, property)], failed[0].Findings);
    }

    [Then("la livraison est bloquée")]
    public async Task TheDeliveryIsBlocked()
    {
        Assert.False((await checkDelivery.HandleAsync(new CheckDeliveryQuery(Proposal.Value, Payments), TestContext.Current.CancellationToken)).Deliverable);
        Assert.False((await retrieveProposal.HandleAsync(new RetrieveProposalQuery(Proposal, Payments), TestContext.Current.CancellationToken)).Approved);
        await Assert.ThrowsAsync<ArchiveUnavailableException>(() => downloadArchive.HandleAsync(new DownloadExamplesArchiveQuery(Proposal, Payments), TestContext.Current.CancellationToken).AsTask());
        Assert.Empty(packed);
    }

    // S3_Claire lit une description de PR groupée par gravité et la modifie
    [Given(@"^une proposition avec un changement cassant et trois compatibles :$")]
    public async Task AProposalWithOneBreakingAndThreeCompatibleChanges(DataTable changes)
    {
        drafts = [.. changes.Rows.Select(row => new ReviewItemDraft(new OperationKey(row["opération"]), row["exemple"], "nominal",
            null, [], [], null, SeverityTexts[Severities[row["gravité"]]]))];
        await Submit(ExamplesFile, "kind: APIExamples\n");
    }

    [When(@"Claire ouvre la description de PR")]
    public async Task ClaireOpensThePullRequestDescription() =>
        description = await prepareDescription.HandleAsync(new PreparePullRequestDescriptionQuery(Proposal, Payments), TestContext.Current.CancellationToken);

    [Then(@"^les changements sont groupés en « (\w+) \((\d+)\) » et « (\w+) \((\d+)\) »$")]
    public void TheChangesAreGroupedBySeverity(string first, int firstCount, string second, int secondCount)
    {
        Assert.NotNull(description);
        Assert.Equal([Severities[first] + " " + firstCount, Severities[second] + " " + secondCount],
            description.Groups.Select(group => group.Severity + " " + group.Changes.Count));
        Assert.Contains("\n## " + first + " (" + firstCount + ")\n", description.Text.Body.Value, StringComparison.Ordinal);
        Assert.Contains("\n## " + second + " (" + secondCount + ")\n", description.Text.Body.Value, StringComparison.Ordinal);
    }

    [Then(@"^le changement cassant « ([^»]+) » a son lien de revue$")]
    public void TheBreakingChangeHasItsReviewLink(string operation)
    {
        Assert.NotNull(description);
        ReviewItemKey breaking = new(new OperationKey(operation), new ItemName("nominal"));
        Assert.Equal([breaking], description.Groups.Where(group => group.Severity == Severity.Breaking).SelectMany(group => group.Changes));
        Assert.Contains("](" + DeliveryGates.ReviewPageOfTheTests.LinkTo(Proposal, breaking) + ")", description.Text.Body.Value,
            StringComparison.Ordinal);
    }

    [Then(@"la description est modifiable avant validation")]
    public async Task TheDescriptionCanBeEditedBeforeApproval()
    {
        await editDescription.HandleAsync(new EditPullRequestDescriptionCommand(Proposal, Payments, "foundry: exemples API Pastry 2.0",
            "Relu par Claire : un changement cassant, trois compatibles."), TestContext.Current.CancellationToken);

        var edited = await prepareDescription.HandleAsync(new PreparePullRequestDescriptionQuery(Proposal, Payments), TestContext.Current.CancellationToken);
        Assert.Equal(new PullRequestText("foundry: exemples API Pastry 2.0", "Relu par Claire : un changement cassant, trois compatibles."),
            edited.Text);
        Assert.True(edited.Edited);
    }

    // S4_Claire quitte la prévisualisation sans valider et rien n'est produit
    [Given(@"^une prévisualisation ouverte sur une proposition relue de « ([^»]+) »$")]
    public async Task APreviewOpenOnAReviewedProposal(string api)
    {
        drafts = [new ReviewItemDraft(new OperationKey("GET /pastry"), "nominal", "nominal")];
        await Submit(ExamplesFile, "kind: APIExamples\nmetadata:\n  name: " + api + "\n");
        await AcceptEveryItem();
        commitsBeforePreview = committed.Count;
        preview = await previewDelivery.HandleAsync(new PreviewDeliveryQuery(Proposal, Payments), TestContext.Current.CancellationToken);
    }

    [When(@"Claire quitte sans valider")]
    public void ClaireLeavesWithoutApproving()
    {
        // Leaving the preview calls no use case: nothing is approved.
    }

    [Then("aucun fichier, aucune branche ni aucune archive n'est produit")]
    public async Task NothingIsProduced()
    {
        Assert.NotNull(preview);
        Assert.Equal([ExamplesFile], preview.Files.Select(file => file.Path));
        Assert.Equal(commitsBeforePreview, committed.Count);
        Assert.False((await retrieveProposal.HandleAsync(new RetrieveProposalQuery(Proposal, Payments), TestContext.Current.CancellationToken)).Approved);
        await Assert.ThrowsAsync<ArchiveUnavailableException>(() => downloadArchive.HandleAsync(new DownloadExamplesArchiveQuery(Proposal, Payments), TestContext.Current.CancellationToken).AsTask());
        Assert.Empty(packed);
    }

    private async Task Submit(string path, string content) =>
        await submitProposal.HandleAsync(new SubmitProposalCommand(Proposal, Payments, "API Pastry", "2.0", "api-pastry-2.0",
            [new SubmittedFile(path, content)], [.. drafts], [], [], [], PastryContract), TestContext.Current.CancellationToken);

    private async Task AcceptEveryItem()
    {
        foreach (var draft in drafts)
        {
            await acceptItem.HandleAsync(new AcceptItemCommand(Proposal, Payments, new ReviewItemKey(draft.Operation, new ItemName(draft.ItemName)),
                new Reviewer("Claire")), TestContext.Current.CancellationToken);
        }
    }

    private static AlgorithmReference Algorithm(string text)
    {
        var identifierAndVersion = text.Split(" v");
        return new AlgorithmReference(identifierAndVersion[0], int.Parse(identifierAndVersion[1], System.Globalization.CultureInfo.InvariantCulture));
    }

    /// <summary>The unit of work of the scenarios: records each commit, then stores the proposal.</summary>
    private sealed class RecordingUnitOfWork(InMemoryProposalRepository proposals, List<string> committed) : IUnitOfWork
    {
        public void Commit(Foundry.Domain.Proposal.Proposal proposal)
        {
            committed.Add("committed");
            proposals.Save(proposal);
        }

        public ValueTask CommitAsync(Foundry.Domain.Proposal.Proposal proposal, CancellationToken cancellationToken)
        {
            Commit(proposal);
            return ValueTask.CompletedTask;
        }
    }

    /// <summary>The archive writer of the scenarios: records the paths it packs.</summary>
    private sealed class RecordingArchiveWriter(List<string> packed) : IArchiveWriterGateway
    {
        public byte[] Pack(ProposedFiles files)
        {
            packed.AddRange(files.Paths());
            return [];
        }

        public ValueTask<byte[]> PackAsync(ProposedFiles files, CancellationToken cancellationToken) => ValueTask.FromResult(Pack(files));
    }

    private sealed class French : IPullRequestLanguagesGateway
    {
        public ValueTask<Language> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Language.French);
    }
}
