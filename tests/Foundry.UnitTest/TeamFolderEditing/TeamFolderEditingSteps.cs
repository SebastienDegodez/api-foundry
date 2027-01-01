using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Proposal;
using Foundry.Infrastructure.Proposal;
using Foundry.Infrastructure.Proposals;
using Foundry.Infrastructure.TeamContext;
// Bindings of team-folder-editing.feature: Claire's team folder held as texts in memory, the edits entering through the use
// cases of Team context (RetrieveTeamFolder) and of Proposal and decision (PreviewTeamFolderChange,
// OpenTeamFolderPullRequest), and an in-memory delivery port recording each pull request. Scenario names start with their
// number (S1_, S2_).
using Foundry.Application.Proposal;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.UnitTest.TeamContext;
using Reqnroll;
using static Foundry.Application.Proposal.DeliveryPreviewViewModel;

namespace Foundry.UnitTest.TeamFolderEditing;

[Binding]
public sealed class TeamFolderEditingSteps
{
    private static readonly TeamSpaceId ClaireTeam = new("payments-team");
    private static readonly Reviewer Claire = new("Claire");
    private const string ConfigurationHead = "seed: 4211\nprLanguage: fr\nconfidenceThreshold: ";
    private const string ConfigurationTail = "\nrepositories:\n  github:\n    - payments/order-api\n";

    private readonly InMemoryTeamFolderTexts folder = new();
    private readonly RecordingPullRequestForge forge = new();
    private readonly List<TeamBinding> bindings = [new(ClaireTeam, new RepositoryScope(Forge.GitHub, "payments/order-api"))];
    private readonly RetrieveTeamFolderUseCase retrieveTeamFolder;
    private readonly PreviewTeamFolderChangeUseCase previewChange;
    private readonly OpenTeamFolderPullRequestUseCase openPullRequest;
    private readonly RetrieveOpenedTeamFolderPullRequestUseCase retrieveOpened;
    private readonly TryTeamFolderPullRequestUseCase tryPullRequest;
    private readonly List<Exception> refusals = [];

    private string dictionary = "";
    private string dictionaryText = "";
    private string configuration = "";
    private int valuesBefore;
    private TeamFolderChangePreviewViewModel? preview;

    public TeamFolderEditingSteps()
    {
        IProposalRepositoryReads access = new RepositoryReads(new TeamRepositoryReads(
            AdminBindings.Settings(teamSpace => ClaireTeam.Equals(teamSpace)
                ? new AllowedRepositories([new RepositoryName(Forge.GitHub, "payments/order-api")])
                : AllowedRepositories.None()),
            AdminBindings.Bindings(teamSpace => new BoundRepositories(bindings
                .Where(binding => binding.TeamSpace.Equals(teamSpace)).Select(binding => binding.Scope)))));
        IRepositoryOwners owners = new ProposalRepositoryOwners(new TeamSpaceRepositoryOwners(new InstanceOwners(bindings)));
        ITeamFolderRevisionSources revise = TeamFolderReads.Of(folder);
        retrieveTeamFolder = new RetrieveTeamFolderUseCase(folder, folder, new TeamRepositoryReads(
            AdminBindings.Settings(_ => AllowedRepositories.None()), AdminBindings.Bindings(_ => new BoundRepositories([]))), Contributor.OfTheTeam);
        previewChange = new PreviewTeamFolderChangeUseCase(revise, new French(), new Wording(), Contributor.OfTheTeam);
        OpenTeamFolderSources reads = new(access, owners, new French(), Contributor.OfTheTeam);
        openPullRequest = new OpenTeamFolderPullRequestUseCase(reads, revise, new Wording(), forge, new PublishedEvents());
        tryPullRequest = new TryTeamFolderPullRequestUseCase(reads, revise, new Wording());
        retrieveOpened = new RetrieveOpenedTeamFolderPullRequestUseCase(revise, forge, Contributor.OfTheTeam);
    }

    [Given(@"^le dictionnaire « (.+) » de l'équipe de Claire, champ « (.+) », avec (\D.*)$")]
    public void TheDictionaryWithTheseValues(string name, string field, string values) =>
        Store(name, field, values.Split(", "));

    [Given(@"^le dictionnaire « (.+) » de l'équipe de Claire, champ « (.+) », avec (\d+) valeurs$")]
    public void TheDictionaryWithThisManyValues(string name, string field, int count) =>
        Store(name, field, [.. Enumerable.Range(1, count).Select(value => "Valeur " + value)]);

    [Given(@"^la configuration de l'équipe de Claire avec le seuil de confiance « (.+) »$")]
    public async Task TheConfigurationWithTheThreshold(string threshold)
    {
        configuration = ConfigurationHead + threshold + ConfigurationTail;
        folder.Configure(ClaireTeam, configuration);
    }

    [When(@"^Claire y ajoute la valeur « (.+) » et prévisualise la PR$")]
    public async Task ClaireAddsTheValueAndPreviews(string value)
    {
        valuesBefore = (await retrieveTeamFolder.HandleAsync(new RetrieveTeamFolderQuery(ClaireTeam), TestContext.Current.CancellationToken)).Dictionaries
            .Where(editable => editable.Name == dictionary).Select(editable => editable.Values).DefaultIfEmpty(-1).First();
        preview = await AttemptAsync(() => previewChange.HandleAsync(new PreviewTeamFolderChangeQuery(ClaireTeam,
            new DictionaryEdit(dictionary, dictionaryText + value + "\n"), Claire), TestContext.Current.CancellationToken));
    }

    [When(@"^Claire y ajoute une ligne vide en (\d+) puis la valeur « (.+) » et valide$")]
    public async Task ClaireAddsAnEmptyLineThenAValue(int line, string value)
    {
        Assert.Equal(line - 1, PlainText.Lines(dictionaryText).Count);
        TeamFolderEdit edit = new DictionaryEdit(dictionary, dictionaryText + "\n" + value + "\n");
        preview = await AttemptAsync(() => previewChange.HandleAsync(new PreviewTeamFolderChangeQuery(ClaireTeam, edit, Claire), TestContext.Current.CancellationToken));
        await AttemptAsync(() => OpenedAsync(ClaireTeam, edit, Claire,
            RepositoryBranch.Of(Forge.GitHub, "payments/order-api", "main")));
    }

    [Given(@"^l'administrateur a lié « (.+) » à l'équipe de Claire et « (.+) » à l'équipe « (.+) »$")]
    public void TheAdministratorBoundOverlappingScopes(string claireScope, string otherScope, string otherTeam)
    {
        bindings.Clear();
        bindings.Add(new TeamBinding(ClaireTeam, new RepositoryScope(Forge.GitHub, claireScope)));
        bindings.Add(new TeamBinding(new TeamSpaceId(otherTeam), new RepositoryScope(Forge.GitHub, otherScope)));
    }

    [When(@"^Claire passe le seuil à « (.+) » et ouvre la PR sur la branche « (.+) » du dépôt « (.+) »$")]
    public async Task ClaireRaisesTheThresholdAndOpens(string threshold, string branch, string repository) =>
        await AttemptAsync(() => OpenedAsync(ClaireTeam,
            new ConfidenceThresholdEdit(threshold), Claire, RepositoryBranch.Of(Forge.GitHub, repository, branch)));

    [When(@"^Claire passe le seuil à « (.+) » et essaie la PR sur la branche « (.+) » du dépôt « (.+) »$")]
    public async Task ClaireRaisesTheThresholdAndTries(string threshold, string branch, string repository) =>
        preview = await AttemptAsync(() => tryPullRequest.HandleAsync(new TryTeamFolderPullRequestQuery(new OpenTeamFolderPullRequestCommand(ClaireTeam,
            new TeamFolderChangeId(new ConfidenceThresholdEdit(threshold), RepositoryBranch.Of(Forge.GitHub, repository, branch)), Claire)), TestContext.Current.CancellationToken));

    [Then(@"^l'essai annonce le seul fichier « (.+) », sa branche et le titre « (.+) »$")]
    public void TheTryTellsTheOnlyFile(string path, string title)
    {
        ThePreviewChangesTheOnlyFile(path);
        Assert.StartsWith("foundry/config-", preview!.Branch, StringComparison.Ordinal);
        Assert.Equal(title, preview.Title);
    }

    [Then(@"^aucune PR n'est ouverte$")]
    public void NoPullRequestIsOpened() => Assert.Empty(forge.Opened());

    [Then(@"^l'essai est refusé parce que « (.+) » n'est pas un seuil$")]
    public void TheTryIsRefusedForItsThreshold(string threshold)
    {
        Assert.True(refusals.Count == 1, "refusals: " + string.Join(", ", refusals));
        Assert.Equal(threshold, Assert.IsType<ConfidenceThresholdInvalidException>(refusals[0]).Text);
    }

    [Then(@"^la prévisualisation modifie le seul fichier « (.+) »$")]
    public void ThePreviewChangesTheOnlyFile(string path)
    {
        Assert.True(preview is not null, "refused: " + string.Join(", ", refusals));
        Assert.Equal(path, preview.Path);
    }

    [Then(@"^elle ajoute la seule ligne « (.+) » et n'en retire aucune$")]
    public void ItAddsTheOnlyLine(string line)
    {
        Assert.Equal(1, preview!.AddedLines);
        Assert.Equal(0, preview.RemovedLines);
        Assert.Equal([line], Lines(LineKind.Added));
        Assert.Empty(Lines(LineKind.Removed));
    }

    [Then(@"^le dictionnaire passe de (\d+) à (\d+) valeurs$")]
    public void TheDictionaryGoesFromTo(int before, int after)
    {
        Assert.Equal(before, valuesBefore);
        var revised = preview!.Diff.Where(line => line.Kind != LineKind.Removed).Select(line => line.Text).ToList();
        Assert.Equal(after, revised.Count - 1);
    }

    [Then(@"^une PR est ouverte sur « (.+) » avec le seul fichier « (.+) »$")]
    public void APullRequestIsOpenedWithTheOnlyFile(string repository, string path)
    {
        var delivery = OnlyDelivery();
        Assert.Equal(new RepositoryName(Forge.GitHub, repository), delivery.Base().Repository);
        Assert.Equal([path], delivery.Files().Paths());
    }

    [Then(@"^ce fichier porte « (.+) » à la place de « (.+) », ses autres lignes inchangées$")]
    public void TheFileHoldsTheNewLineInPlaceOfTheOld(string revisedLine, string currentLine)
    {
        var file = OnlyDelivery().Files().First();
        Assert.Contains(currentLine + "\n", configuration, StringComparison.Ordinal);
        Assert.Equal(configuration.Replace(currentLine + "\n", revisedLine + "\n", StringComparison.Ordinal), file.Content);
    }

    [Then(@"^l'édition est refusée avec la ligne vide (\d+) de « (.+) »$")]
    public void TheEditIsRefusedWithTheEmptyLine(int line, string name)
    {
        Assert.Equal(2, refusals.Count);
        foreach (var refusal in refusals)
        {
            var empty = Assert.IsType<DictionaryLineEmptyException>(refusal);
            Assert.Equal(name, empty.Name.Value);
            Assert.Equal(line, empty.Line);
        }
    }

    [Then(@"^aucune PR n'est préparée$")]
    public void NoPullRequestIsPrepared()
    {
        Assert.Null(preview);
        Assert.Empty(forge.Opened());
    }

    [Then(@"^le dépôt « (.+) » n'est pas atteint, comme un dépôt où la GitHub App n'est pas installée$")]
    public void TheRepositoryIsNotReached(string repository)
    {
        Assert.True(refusals.Count == 1, "refusals: " + string.Join(", ", refusals));
        var notFound = Assert.IsType<ForgeRepositoryNotFoundException>(refusals[0]);
        Assert.Equal(repository, notFound.Base.Repository.Value);
    }

    [Then(@"^le dépôt « (.+) » est refusé comme celui de l'équipe « (.+) »$")]
    public void TheRepositoryIsAnotherTeams(string repository, string owner)
    {
        Assert.True(refusals.Count == 1, "refusals: " + string.Join(", ", refusals));
        var refused = Assert.IsType<RepositoryOwnedByAnotherTeamException>(refusals[0]);
        Assert.Equal(repository, refused.Repository.Value);
        Assert.Equal([new TeamSpaceId(owner)], refused.Owner.Teams);
    }

    private void Store(string name, string field, IReadOnlyList<string> values)
    {
        dictionary = name;
        dictionaryText = field + "\n" + string.Concat(values.Select(value => value + "\n"));
        folder.Dictionary(ClaireTeam, name, dictionaryText);
    }

    private T? Attempt<T>(Func<T> action)
        where T : class
    {
        try
        {
            return action();
        }
        catch (Exception refused) when (refused is not Xunit.Sdk.XunitException)
        {
            refusals.Add(refused);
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
        catch (Exception refused) when (refused is not Xunit.Sdk.XunitException)
        {
            refusals.Add(refused);
            return null;
        }
    }

    private List<string> Lines(LineKind kind) =>
        [.. preview!.Diff.Where(line => line.Kind == kind).Select(line => line.Text)];

    private Domain.Proposal.PullRequestDelivery OnlyDelivery()
    {
        var deliveries = forge.Opened();
        Assert.True(deliveries.Count == 1, "refusals: " + string.Join(", ", refusals));
        return deliveries[0];
    }

    private sealed class InstanceOwners(List<TeamBinding> bindings) : IInstanceBindings
    {
        public ValueTask<RepositoryOwners> OwnersAsync(CancellationToken cancellationToken) => new(new RepositoryOwners(bindings));
    }

    private sealed class French : IPullRequestLanguagesGateway
    {
        public ValueTask<Language> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Language.French);

    }

    private sealed class Wording : ITeamFolderWording
    {
        public string Title(Language language, string path) => "Modifier " + path;

        public string Body(Language language, string author, int addedLines, int removedLines) =>
            "Modifié dans Foundry par " + author + " : +" + addedLines + " −" + removedLines;

        public string Flagged(Language language, string path, string kind) => "Attention : " + path + " (" + kind + ")";
    }
}
