using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Proposal;
using Foundry.Infrastructure.Proposal;
using Foundry.Infrastructure.TeamContext;
using Foundry.UnitTest.TeamSpace;
using Foundry.Application.TeamSpace;
using Foundry.Application.Traffic;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Proposals;
// Bindings of traffic-dictionary-values.feature: the traffic of Claire's team kept by an in-memory exchange log and read
// through Traffic observation's ListObservedExchanges, her team's dictionaries in an in-memory team folder, the proposals
// read through the use case of Test design (ListDictionaryProposals, whose Proposed query answers the value to discard), and
// discarded through Team context's DiscardTeamValue, the discard kept by its memory journal, and an accepted value previewed and opened through those of Proposal and decision
// (PreviewTeamFolderChange, OpenTeamFolderPullRequest) onto an in-memory forge, the edit built, as the web page builds it,
// from the proposal Test design finds. Each observed value is the response body of one GET /orders/{id} call, the field
// written as nested members. Scenario names start with their number (S1_, S2_).
using System.Text.Json.Nodes;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.UnitTest.TeamContext;
using Foundry.UnitTest.TeamFolderEditing;
using Foundry.UnitTest.TeamMemoryScenarios;
using Foundry.UnitTest.TrafficDeduplication;
using Reqnroll;
using static Foundry.Application.Proposal.DeliveryPreviewViewModel;

namespace Foundry.UnitTest.TrafficDictionaryValues;

[Binding]
public sealed class TrafficDictionaryValuesSteps
{
    private static readonly TeamSpaceId ClaireTeam = new("payments-team");
    private static readonly Reviewer Claire = new("Claire");

    private readonly InMemoryObservedCalls traffic = new();
    private readonly InMemoryTeamFolderTexts folder = new();
    private readonly RecordedMemoryJournal journal = new();
    private readonly RecordingForge forge = new();
    private readonly Dictionary<TeamSpaceId, string> repositories = new() { [ClaireTeam] = "payments/order-api" };
    private readonly ListDictionaryProposalsUseCase listProposals;
    private readonly DiscardTeamValueUseCase discard;
    private readonly PreviewTeamFolderChangeUseCase previewChange;
    private readonly OpenTeamFolderPullRequestUseCase openPullRequest;
    private readonly RetrieveOpenedTeamFolderPullRequestUseCase retrieveOpened;
    private readonly List<Exception> refusals = [];

    private DictionaryProposalListViewModel? proposals;
    private TeamFolderChangePreviewViewModel? preview;
    private int orders;

    public TrafficDictionaryValuesSteps()
    {
        var access = AdminBindings.DeclaredAndBound(AdminBindings.Settings(teamSpace =>
            repositories.TryGetValue(teamSpace, out var repository)
                ? new AllowedRepositories([new RepositoryName(Forge.GitHub, repository)])
                : AllowedRepositories.None()));
        var exchanges = new ObservedTrafficExchanges(new TrafficObservations(traffic, traffic, traffic));
        var dictionaries = new TeamDictionaryFiles(new TeamSpaceSettings(folder, new NoTeamAiChoices()));
        var discards = new TeamValueDiscards(new TeamSpaceDiscards(journal));
        listProposals = new ListDictionaryProposalsUseCase(exchanges, dictionaries, discards, Contributor.OfTheTeam);
        discard = new DiscardTeamValueUseCase(journal, Contributor.OfTheTeam);
        ITeamFolderRevisionSources revise = new TeamFolderRevisionSources(new TeamSpaceFolderTexts(folder), new TeamSpaceMemory(folder, journal));
        previewChange = new PreviewTeamFolderChangeUseCase(revise, new FrenchPullRequests(), new FrenchTeamFolderWording(), Contributor.OfTheTeam);
        openPullRequest = new OpenTeamFolderPullRequestUseCase(
            new OpenTeamFolderSources(access, new ProposalRepositoryOwners(new TeamSpaceRepositoryOwners(new NoOwners())),
                new FrenchPullRequests(), Contributor.OfTheTeam),
            revise, new FrenchTeamFolderWording(), forge, new PublishedEvents());
        retrieveOpened = new RetrieveOpenedTeamFolderPullRequestUseCase(revise, forge, Contributor.OfTheTeam);
    }

    [Given(@"^l'équipe de Claire tient le dictionnaire « ([^»]+) », champ « ([^»]+) », avec (.+)$")]
    public void TheDictionaryOfClairesTeam(string name, string field, string values) =>
        Dictionary(ClaireTeam, name, field, values.Split(", "));

    [Given(@"^« ([^»]+) » tient le dictionnaire « ([^»]+) », champ « ([^»]+) », avec ([^ ]+) et a autorisé le dépôt « ([^»]+) »$")]
    public void AnotherTeamHoldsTheDictionaryAndAllowsTheRepository(string teamSpace, string name, string field, string value, string repository)
    {
        Dictionary(new TeamSpaceId(teamSpace), name, field, [value]);
        repositories[new TeamSpaceId(teamSpace)] = repository;
    }

    [Given(@"^le trafic de l'équipe de Claire montre (?:encore )?« ([^»]+) » à « ([^»]+) » dans (\d+) appels?$")]
    [When(@"^le trafic de l'équipe de Claire montre (?:encore )?« ([^»]+) » à « ([^»]+) » dans (\d+) appels?$")]
    public void TheTrafficOfClairesTeamShows(string field, string value, int calls)
    {
        for (var call = 0; call < calls; call++)
        {
            orders++;
            traffic.Receive(ClaireTeam, 1, "GET /orders/" + orders, 200, "", Body(field, value));
        }
    }

    [When(@"^Claire ouvre les propositions de dictionnaire$")]
    public async Task ClaireOpensTheDictionaryProposals() =>
        proposals = await listProposals.ListAsync(ClaireTeam, TestContext.Current.CancellationToken);

    [When(@"^un membre de « ([^»]+) » ouvre les propositions de dictionnaire$")]
    public async Task AMemberOfAnotherTeamOpensTheDictionaryProposals(string teamSpace) =>
        proposals = await listProposals.ListAsync(new TeamSpaceId(teamSpace), TestContext.Current.CancellationToken);

    [When(@"^Claire accepte « ([^»]+) » de « ([^»]+) » et prévisualise la PR$")]
    public async Task ClaireAcceptsAndPreviews(string value, string field) =>
        preview = await AttemptAsync(async () => await previewChange.HandleAsync(new PreviewTeamFolderChangeQuery(ClaireTeam, await Accepted(ClaireTeam, field, value), Claire), TestContext.Current.CancellationToken));

    [When(@"^Claire accepte « ([^»]+) » de « ([^»]+) » et ouvre la PR sur la branche « ([^»]+) » du dépôt « ([^»]+) »$")]
    public async Task ClaireAcceptsAndOpens(string value, string field, string branch, string repository) =>
        await AttemptAsync(async () => await OpenedAsync(ClaireTeam, await Accepted(ClaireTeam, field, value), Claire,
            RepositoryBranch.Of(Forge.GitHub, repository, branch)));

    [When(@"^Claire écarte la valeur du trafic « ([^»]+) » de « ([^»]+) »$")]
    public async Task ClaireDiscards(string value, string field)
    {
        var proposed = await listProposals.ProposedAsync(ClaireTeam, field, value, TestContext.Current.CancellationToken);
        await discard.HandleAsync(new DiscardTeamValueCommand(ClaireTeam, proposed.Field, proposed.Value, Claire.Name), TestContext.Current.CancellationToken);
    }

    [Then(@"^« ([^»]+) » de « ([^»]+) » est proposé au dictionnaire « ([^»]+) » avec (\d+) observations$")]
    public void TheValueIsProposedToTheDictionary(string value, string field, string dictionary, int observations) =>
        Assert.Equal([new DictionaryProposalListViewModel.ProposedTrafficValue(field, value, observations, dictionary)], proposals!.Proposed);

    [Then(@"^aucune valeur n'est proposée au dictionnaire$")]
    public async Task NoValueIsProposed()
    {
        var read = proposals ?? await listProposals.ListAsync(ClaireTeam, TestContext.Current.CancellationToken);
        Assert.Empty(read.Proposed);
    }

    [Then(@"^la prévisualisation modifie « ([^»]+) » en ajoutant la seule ligne « ([^»]+) »$")]
    public void ThePreviewAddsTheOnlyLine(string path, string line)
    {
        Assert.True(preview is not null, "refused: " + string.Join(", ", refusals));
        Assert.Equal(path, preview.Path);
        Assert.Equal(1, preview.AddedLines);
        Assert.Equal(0, preview.RemovedLines);
        Assert.Equal([line], preview.Diff.Where(changed => changed.Kind == LineKind.Added).Select(changed => changed.Text));
    }

    [Then(@"^la PR est ouverte sur « ([^»]+) » avec le seul fichier « ([^»]+) »$")]
    public void ThePullRequestIsOpenedWithTheOnlyFile(string repository, string path)
    {
        Assert.Empty(refusals);
        var delivery = forge.Opened()[0];
        Assert.Equal(repository, delivery.Base().Repository.Value);
        Assert.Equal([path], delivery.Files().Select(file => file.Path));
    }

    [Then(@"^ce dictionnaire se termine par la ligne « ([^»]+) » et garde toutes les autres$")]
    public void TheDictionaryEndsWithTheLine(string line)
    {
        var revised = forge.Opened()[0].Files().First().Content;
        var current = folder.DictionaryText(ClaireTeam, new DictionaryName("order-status.csv"));
        Assert.NotNull(current);
        Assert.Equal(current + line + "\n", revised);
    }

    [Then(@"^l'acceptation de « ([^»]+) » de « ([^»]+) » est refusée sans qu'aucune PR ne soit préparée$")]
    public async Task TheAcceptanceIsRefused(string value, string field) => await RefusedAcceptance(ClaireTeam, field, value);

    [Then(@"^l'acceptation de « ([^»]+) » de « ([^»]+) » par « ([^»]+) » est refusée sans qu'aucune PR ne soit préparée$")]
    public async Task TheAcceptanceByAnotherTeamIsRefused(string value, string field, string teamSpace) =>
        await RefusedAcceptance(new TeamSpaceId(teamSpace), field, value);

    private async Task RefusedAcceptance(TeamSpaceId teamSpaceId, string field, string value)
    {
        await AttemptAsync(async () => await previewChange.HandleAsync(new PreviewTeamFolderChangeQuery(teamSpaceId, await Accepted(teamSpaceId, field, value), Claire), TestContext.Current.CancellationToken));
        await AttemptAsync(async () => await OpenedAsync(teamSpaceId, await Accepted(teamSpaceId, field, value), Claire,
            RepositoryBranch.Of(Forge.GitHub, repositories[teamSpaceId], "main")));
        Assert.True(refusals.Count == 2, string.Join(", ", refusals));
        Assert.All(refusals, refusal => Assert.IsType<ObservedValueNotFoundException>(refusal));
        Assert.Empty(forge.Opened());
    }

    /// <summary>The edit the web page builds from the proposal of a value.</summary>
    private async Task<DictionaryAddition> Accepted(TeamSpaceId teamSpaceId, string field, string value)
    {
        var proposed = await listProposals.ProposedAsync(teamSpaceId, field, value, TestContext.Current.CancellationToken);
        return new DictionaryAddition(proposed.Dictionary, proposed.Value);
    }

    /// <summary>A CSV dictionary of the team space: its field, then one value a line.</summary>
    private void Dictionary(TeamSpaceId teamSpaceId, string name, string field, IEnumerable<string> values) =>
        folder.Dictionary(teamSpaceId, name, string.Concat(values.Prepend(field).Select(line => line + "\n")));

    /// <summary>A JSON body holding the value at the dotted field, as nested members.</summary>
    private static string Body(string field, string value) =>
        field.Split('.').Reverse().Aggregate((JsonNode)JsonValue.Create(value), (nested, name) => new JsonObject { [name] = nested })
            .ToJsonString();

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
}
