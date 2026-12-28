using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Proposal;
using Foundry.Infrastructure.Proposal;
using Foundry.Infrastructure.TeamContext;
using Foundry.UnitTest.TeamSpace;
using Foundry.Infrastructure.Proposals;
// Bindings of team-memory.feature: Claire's corrections entering Team context through the published event
// ProposalItemCorrected (handled by RememberProposalCorrectionHandler), her team's memory read and discarded through the
// use cases of Team context, the promotion previewed and opened through those of Proposal and decision
// (PreviewTeamFolderChange, OpenTeamFolderPullRequest) onto an in-memory forge, and a generation through GenerateExamples.
// Scenario names start with their number (S1_, S2_).
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Proposal.Published;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TeamContext;
using Reqnroll;
using static Foundry.Application.Proposal.DeliveryPreviewViewModel;
using Foundry.Infrastructure.Design;

namespace Foundry.UnitTest.TeamMemoryScenarios;

[Binding]
public sealed class TeamMemorySteps
{
    private static readonly TeamSpaceId ClaireTeam = new("payments-team");
    private static readonly Reviewer Claire = new("Claire");

    private readonly RecordedMemoryJournal journal = new();
    private readonly MemoryTeamFolder folder = new();
    private readonly RecordingForge forge = new();
    private readonly Dictionary<TeamSpaceId, string> repositories = new() { [ClaireTeam] = "payments/order-api" };
    private readonly RememberProposalCorrectionHandler remember;
    private readonly RetrieveTeamMemoryUseCase retrieveMemory;
    private readonly DiscardLearnedValueUseCase discard;
    private readonly PreviewTeamFolderChangeUseCase previewChange;
    private readonly OpenTeamFolderPullRequestUseCase openPullRequest;
    private readonly RetrieveOpenedTeamFolderPullRequestUseCase retrieveOpened;
    private readonly InMemoryContractReader contractReader = new();
    private readonly InMemoryProposalRepository proposals = new();
    private readonly ProposeContractExamplesUseCase generateExamples;
    private readonly List<Exception> refusals = [];

    private TeamMemoryOverviewViewModel? memory;
    private TeamFolderChangePreviewViewModel? preview;
    private ProposalReviewViewModel? review;
    private int correctedProposals;

    public TeamMemorySteps()
    {
        var access = AdminBindings.DeclaredAndBound(AdminBindings.Settings(teamSpace =>
            repositories.TryGetValue(teamSpace, out var repository)
                ? new AllowedRepositories([new RepositoryName(Forge.GitHub, repository)])
                : AllowedRepositories.None()));
        remember = new RememberProposalCorrectionHandler(journal);
        retrieveMemory = new RetrieveTeamMemoryUseCase(journal, folder, Contributor.OfTheTeam);
        discard = new DiscardLearnedValueUseCase(journal, folder, Contributor.OfTheTeam);
        ITeamFolderRevisionSources revise = new TeamFolderRevisionSources(new TeamSpaceFolderTexts(folder), new TeamSpaceMemory(folder, journal));
        previewChange = new PreviewTeamFolderChangeUseCase(revise, new FrenchPullRequests(), new FrenchTeamFolderWording(), Contributor.OfTheTeam);
        openPullRequest = new OpenTeamFolderPullRequestUseCase(
            new OpenTeamFolderSources(access, new ProposalRepositoryOwners(new TeamSpaceRepositoryOwners(new NoOwners())),
                new FrenchPullRequests(), Contributor.OfTheTeam),
            revise, new FrenchTeamFolderWording(), forge, new PublishedEvents());
        retrieveOpened = new RetrieveOpenedTeamFolderPullRequestUseCase(revise, forge, Contributor.OfTheTeam);
        generateExamples = ContractExampleProposals.Of(
            new TeamGenerationSettings(new TeamSpaceSettings(folder, new NoTeamAiChoices())),
            contractReader,
            new NameWriter(),
            AlgorithmCatalog.Of([]),
            new SeededDrawSource());
    }

    [Given(@"^Claire a corrigé « ([^»]+) » en « ([^»]+) » dans (\d+) propositions?$")]
    public async Task ClaireCorrectedTheFieldInProposals(string field, string value, int proposalCount)
    {
        for (var proposal = 0; proposal < proposalCount; proposal++)
        {
            await Correct(field, value);
        }
    }

    [Given(@"^Claire a corrigé « ([^»]+) » en « ([^»]+) » (\d+) fois dans la même proposition$")]
    public async Task ClaireCorrectedTheFieldTimesInOneProposal(string field, string value, int times)
    {
        var proposal = NextProposal();
        for (var time = 0; time < times; time++)
        {
            await remember.HandleAsync(new ProposalItemCorrected(ClaireTeam, proposal, "request.body." + field, value, Claire.Name),
                TestContext.Current.CancellationToken);
        }
    }

    [Given(@"^« ([^»]+) » a autorisé le dépôt « ([^»]+) »$")]
    public void TheTeamAllowedTheRepository(string teamSpace, string repository) =>
        repositories[new TeamSpaceId(teamSpace)] = repository;

    [Given(@"^le fichier « \.foundry/memory/([^»]+) » de l'équipe de Claire, champ « ([^»]+) », avec ([^»]+)$")]
    public void TheMemoryFileOfClairesTeam(string file, string field, string values) =>
        folder.Store(ClaireTeam, file, field, values.Split(", "));

    [Given(@"^une API Customers dont « créer un client » reçoit un « customer.id » sans exemple$")]
    public void AnApiCustomersWhoseCustomerIdDeclaresNoExample() =>
        contractReader.Prepare(CustomerContracts.Document(CustomerContracts.Customers()).Name, CustomerContracts.Customers());

    [When(@"^Claire ouvre la mémoire de son équipe$")]
    public async Task ClaireOpensHerTeamsMemory()
    {
        memory = await retrieveMemory.HandleAsync(new RetrieveTeamMemoryQuery(ClaireTeam), TestContext.Current.CancellationToken);
    }

    [When(@"^un membre de « ([^»]+) » ouvre la mémoire de son équipe$")]
    public async Task AMemberOfAnotherTeamOpensItsMemory(string teamSpace)
    {
        memory = await retrieveMemory.HandleAsync(new RetrieveTeamMemoryQuery(new TeamSpaceId(teamSpace)), TestContext.Current.CancellationToken);
    }

    [When(@"^Claire promeut « ([^»]+) » de « ([^»]+) » et ouvre la PR sur la branche « ([^»]+) » du dépôt « ([^»]+) »$")]
    public async Task ClairePromotesAndOpens(string value, string field, string branch, string repository) =>
        await AttemptAsync(() => OpenedAsync(ClaireTeam, new MemoryPromotion(field, value),
            Claire, RepositoryBranch.Of(Forge.GitHub, repository, branch)));

    [When(@"^Claire promeut « ([^»]+) » de « ([^»]+) » et prévisualise la PR$")]
    public async Task ClairePromotesAndPreviews(string value, string field) =>
        preview = await AttemptAsync(() => previewChange.HandleAsync(new PreviewTeamFolderChangeQuery(ClaireTeam, new MemoryPromotion(field, value), Claire), TestContext.Current.CancellationToken));

    [When(@"^Claire rejette « ([^»]+) » de « ([^»]+) »$")]
    public Task ClaireDiscards(string value, string field) =>
        discard.HandleAsync(new DiscardLearnedValueCommand(ClaireTeam, field, value, Claire.Name), TestContext.Current.CancellationToken);

    [When(@"^Claire corrige encore « ([^»]+) » en « ([^»]+) »$")]
    public Task ClaireCorrectsAgain(string field, string value) => Correct(field, value);

    [When(@"^Claire génère les exemples de l'API Customers$")]
    public async Task ClaireGeneratesTheExamplesOfApiCustomers()
    {
        await generateExamples.HandleAsync(new GenerateExamplesQuery("memory-1", ClaireTeam, CustomerContracts.Document(CustomerContracts.Customers())), TestContext.Current.CancellationToken).SubmittedIn(proposals, TestContext.Current.CancellationToken);
        review = await new RetrieveProposalUseCase(proposals, Contributor.OfTheTeam).HandleAsync(new RetrieveProposalQuery(new ProposalId("memory-1"), ClaireTeam), TestContext.Current.CancellationToken);
    }

    [Then(@"^la valeur « ([^»]+) » de « ([^»]+) » est proposée à la promotion avec (\d+) confirmations$")]
    public void TheValueIsProposedWithConfirmations(string value, string field, int confirmations) =>
        Assert.Equal([new TeamMemoryOverviewViewModel.ProposedValue(field, value, confirmations)], memory!.Proposed);

    [Then(@"^aucune valeur n'est proposée à la promotion$")]
    public async Task NoValueIsProposed()
    {
        var read = memory ?? await retrieveMemory.HandleAsync(new RetrieveTeamMemoryQuery(ClaireTeam), TestContext.Current.CancellationToken);
        Assert.Empty(read.Proposed);
    }

    [Then(@"^la valeur « ([^»]+) » de « ([^»]+) » n'est plus proposée à la promotion$")]
    public async Task TheValueIsNoLongerProposed(string value, string field)
    {
        Assert.DoesNotContain((await retrieveMemory.HandleAsync(new RetrieveTeamMemoryQuery(ClaireTeam), TestContext.Current.CancellationToken)).Proposed,
            proposed => proposed.Field == field && proposed.Value == value);
    }

    [Then(@"^la PR de promotion est ouverte sur « ([^»]+) » avec le seul fichier « ([^»]+) »$")]
    public void ThePromotionPullRequestIsOpenedWithTheOnlyFile(string repository, string path)
    {
        Assert.Empty(refusals);
        var delivery = forge.Opened()[0];
        Assert.Equal(repository, delivery.Base().Repository.Value);
        Assert.Equal([path], delivery.Files().Select(file => file.Path));
    }

    [Then(@"^ce fichier de mémoire ajoute la seule ligne « ([^»]+) » et n'en retire aucune$")]
    public void TheMemoryFileAddsTheOnlyLine(string line)
    {
        var revised = forge.Opened()[0].Files().First().Content;
        var current = folder.MemoryText(ClaireTeam, new DictionaryName("customers.yaml"));
        Assert.NotNull(current);
        Assert.Equal(current + "  " + line + "\n", revised);
    }

    [Then(@"^la prévisualisation crée le fichier « ([^»]+) » avec les lignes « ([^»]+) » et « ([^»]+) »$")]
    public void ThePreviewCreatesTheFile(string path, string first, string second)
    {
        Assert.True(preview is not null, "refused: " + string.Join(", ", refusals));
        Assert.Equal(path, preview.Path);
        Assert.Equal(0, preview.RemovedLines);
        Assert.All(preview.Diff, line => Assert.Equal(LineKind.Added, line.Kind));
        Assert.Equal([first, second], preview.Diff.Select(line => line.Text.Trim()));
    }

    [Then(@"^« customer.id » vaut « ([^»]+) » avec l'origine « ([^»]+) »$")]
    public void TheCustomerIdIsWithTheOrigin(string value, string origin)
    {
        var traced = review!.Items
            .Where(item => item.Key.Operation == CustomerContracts.CreateCustomer)
            .SelectMany(item => item.Values)
            .FirstOrDefault(candidate => candidate.Path == "request.body.customer.id")
            ?? throw new Xunit.Sdk.XunitException("aucune valeur de customer.id : " + review.Items);
        Assert.Equal("\"" + value + "\"", traced.Value());
        Assert.Equal(origin, traced.Origin());
    }

    [Then(@"^la promotion de « ([^»]+) » de « ([^»]+) » est refusée sans qu'aucune PR ne soit préparée$")]
    public async Task ThePromotionIsRefused(string value, string field) => await RefusedPromotion(ClaireTeam, field, value);

    [Then(@"^la promotion de « ([^»]+) » de « ([^»]+) » par « ([^»]+) » est refusée sans qu'aucune PR ne soit préparée$")]
    public async Task ThePromotionByAnotherTeamIsRefused(string value, string field, string teamSpace) =>
        await RefusedPromotion(new TeamSpaceId(teamSpace), field, value);

    private async Task RefusedPromotion(TeamSpaceId teamSpaceId, string field, string value)
    {
        await AttemptAsync(() => previewChange.HandleAsync(new PreviewTeamFolderChangeQuery(teamSpaceId, new MemoryPromotion(field, value), Claire), TestContext.Current.CancellationToken));
        await AttemptAsync(() => OpenedAsync(teamSpaceId, new MemoryPromotion(field, value),
            Claire, RepositoryBranch.Of(Forge.GitHub, repositories[teamSpaceId], "main")));
        Assert.True(refusals.Count == 2, string.Join(", ", refusals));
        Assert.All(refusals, refusal => Assert.IsType<LearnedValueNotFoundException>(refusal));
        Assert.Empty(forge.Opened());
    }

    private Task Correct(string field, string value) =>
        remember.HandleAsync(new ProposalItemCorrected(ClaireTeam, NextProposal(), "request.body." + field, value, Claire.Name),
            TestContext.Current.CancellationToken);

    private string NextProposal()
    {
        correctedProposals++;
        return "proposal-" + correctedProposals;
    }

    private T? Attempt<T>(Func<T> action)
        where T : class
    {
        try
        {
            return action();
        }
        catch (Exception refusal) when (refusal is not Xunit.Sdk.XunitException)
        {
            refusals.Add(refusal);
            return null;
        }
    }

    /// <summary>Opens the pull request of that change as the entry point does: the command, then the query that reads it back.</summary>
    private async ValueTask<OpenedPullRequest> OpenedAsync(TeamSpaceId teamSpaceId, TeamFolderEdit edit, Reviewer author, RepositoryBranch @base)
    {
        var change = new TeamFolderChangeId(edit, @base);
        await openPullRequest.HandleAsync(new OpenTeamFolderPullRequestCommand(teamSpaceId, change, author), TestContext.Current.CancellationToken);
        return await retrieveOpened.HandleAsync(new RetrieveOpenedTeamFolderPullRequestQuery(teamSpaceId, change), TestContext.Current.CancellationToken);
    }

    private async Task<T?> AttemptAsync<T>(Func<ValueTask<T>> action)
        where T : class
    {
        try
        {
            return await action();
        }
        catch (Exception refusal) when (refusal is not Xunit.Sdk.XunitException)
        {
            refusals.Add(refusal);
            return null;
        }
    }

    private sealed class NoOwners : IInstanceBindings
    {
        public ValueTask<RepositoryOwners> OwnersAsync(CancellationToken cancellationToken) => ValueTask.FromResult(RepositoryOwners.None());
    }

    private sealed class FrenchPullRequests : IPullRequestLanguagesGateway
    {
        public ValueTask<Language> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Language.French);

    }

    private sealed class FrenchTeamFolderWording : ITeamFolderWording
    {
        public string Title(Language language, string path) => "Modifier " + path;

        public string Body(Language language, string author, int addedLines, int removedLines) =>
            "Modifié dans Foundry par " + author + " : +" + addedLines + " −" + removedLines;

        public string Flagged(Language language, string path, string kind) => "Attention : " + path + " (" + kind + ")";
    }

    /// <summary>The API's display name as the content of the examples file.</summary>
    private sealed class NameWriter : IApiExamplesWriterGateway
    {

        public ValueTask<string> WriteAsync(ApiIdentity api, ExampleSet examples, CancellationToken cancellationToken) => ValueTask.FromResult(api.DisplayName());
    }
}
