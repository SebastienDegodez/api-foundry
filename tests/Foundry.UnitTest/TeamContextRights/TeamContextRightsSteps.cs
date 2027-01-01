// Bindings of team-context-rights.feature: the use cases that change the team context of payments-team (Team context, and the
// pull requests of Proposal and decision), each run by the person the scenario names, over a team folder, a memory and a forge in
// memory.
using Foundry.Application.Proposal;
using Foundry.Application.Shared;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Proposal;
using Foundry.Infrastructure.Proposals;
using Foundry.Infrastructure.TeamContext;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.ContractTrafficCoverage;
using Foundry.UnitTest.FirstLaunch;
using Foundry.UnitTest.Proposal;
using Foundry.UnitTest.SpaceSettings;
using Foundry.UnitTest.TeamContext;
using Foundry.UnitTest.TeamFolderEditing;
using Foundry.UnitTest.TeamMemoryScenarios;
using Reqnroll;

namespace Foundry.UnitTest.TeamContextRights;

[Binding]
public sealed class TeamContextRightsSteps
{
    private const string Person = "(?:Inès|Karim|Lucas|Nadia|Léa), (Contributeur|Contributrice|Lecteur|Administratrice d'espace|Administratrice de l'instance et Contributrice) de ([a-z-]+), ";
    private const string Dictionary = "name\nMillefeuille\n";
    private const string Field = "customer.id";
    private const string Value = "CUS-20931";
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly RepositoryName OrderApi = new(Forge.GitHub, "payments/order-api");

    private readonly InMemoryTeamFolderTexts folder = new();
    private readonly InMemorySpaceFolder settings = new();
    private readonly RecordedMemoryJournal memory = new();
    private readonly InMemoryTeamSetups setups = new();
    private readonly InMemoryTeamBindings bindings = new();
    private readonly RecordingPullRequestForge forge = new();
    private readonly List<Exception?> outcomes = [];

    [Given(@"^le contexte d'équipe de payments-team, avec un dictionnaire, une valeur apprise et des réglages$")]
    public void TheTeamContext()
    {
        const string configuration = "prLanguage: fr\nconfidenceThreshold: 0.80\n";
        folder.Dictionary(Payments, "pastry-names.csv", Dictionary);
        folder.Configure(Payments, configuration);
        settings.Configure(Payments, configuration);
        bindings.Bind(Payments, new RepositoryScope(Forge.GitHub, OrderApi.Value));
        foreach (var proposal in (string[])["p1", "p2", "p3"])
        {
            memory.Record(Payments, MemoryEntry.Confirmed(LearnedValue.Named(Field, Value)!, proposal), "claire");
        }
    }

    [When("^" + Person + "(prévisualise|essaie|ouvre) la PR (d'un dictionnaire|du seuil de confiance|d'une valeur apprise|des réglages de l'espace)$")]
    public Task ChangesTheTeamFolder(string role, string space, string action, string change)
    {
        var user = Named(role, space);
        TeamFolderEdit edit = change switch
        {
            "d'un dictionnaire" => new DictionaryEdit("pastry-names.csv", Dictionary + "Paris-Brest\n"),
            "du seuil de confiance" => new ConfidenceThresholdEdit("0.90"),
            "d'une valeur apprise" => new MemoryPromotion(Field, Value),
            _ => new SpaceSettingsEdit("en", null),
        };
        var opened = forge.Opened().Count;
        return action switch
        {
            "ouvre" => AttemptAsync(() => OpenAsync(user, edit), () => forge.Opened().Count == opened + 1),
            "essaie" => AttemptAsync(() => new TryTeamFolderPullRequestUseCase(ReadsOf(user), Sources(edit), new Wording())
                .HandleAsync(new TryTeamFolderPullRequestQuery(Payments, Opening(edit), new Reviewer("Inès")), TestContext.Current.CancellationToken).AsTask(), () => forge.Opened().Count == opened),
            _ => AttemptAsync(async () => await new PreviewTeamFolderChangeUseCase(Sources(edit), new French(), new Wording(), user)
                .HandleAsync(new PreviewTeamFolderChangeQuery(Payments, edit, new Reviewer("Inès")), TestContext.Current.CancellationToken), () => true),
        };
    }

    [When("^" + Person + "écarte une valeur (apprise|du trafic)$")]
    public Task DiscardsAValue(string role, string space, string value)
    {
        var user = Named(role, space);
        return AttemptAsync(() => value == "apprise"
            ? new DiscardLearnedValueUseCase(memory, new MemoryTeamFolder(), user)
                .HandleAsync(new DiscardLearnedValueCommand(Payments, Field, Value, "Inès"), TestContext.Current.CancellationToken)
            : new DiscardTeamValueUseCase(memory, user)
                .HandleAsync(new DiscardTeamValueCommand(Payments, "order.status", "DELAYED", "Inès"), TestContext.Current.CancellationToken),
            () => memory.Memory(Payments).Entries.Count == 4);
    }

    [When("^" + Person + "fait le premier lancement$")]
    public Task SetsTheTeamSpaceUp(string role, string space) =>
        AttemptAsync(() => new SetUpTeamSpaceUseCase(setups, bindings, bindings, Named(role, space)).SetUpAsync(new SetUpTeamSpaceCommand(Payments, new SetupAuthor("ines"),
                new TeamSetup(new ContractSource(OrderApi, new ContractFilePattern("**/openapi.yaml")), new DeliveryPlan(DeliveryChannel.PullRequests, null))), TestContext.Current.CancellationToken),
            () => setups.State(Payments) == SetupState.SetUp);

    [Then(@"^le changement est fait$")]
    public void Done() => Assert.Null(outcomes.Last());

    [Then(@"^la première est ouverte et la seconde est refusée : il manque « Contexte d'équipe : Gérer » dans ([a-z-]+)$")]
    public void TheFirstOnly(string space)
    {
        Assert.Equal(2, outcomes.Count);
        Assert.Null(outcomes[0]);
        Assert.Equal(space, Assert.IsType<ContextManagementMissingException>(outcomes[1]).TeamSpace);
        Assert.Single(forge.Opened());
    }

    [Then(@"^le changement est refusé : il manque « Contexte d'équipe : Gérer » dans ([a-z-]+)$")]
    public void ManagementMissing(string space) => Assert.Equal(space, Assert.IsType<ContextManagementMissingException>(outcomes.Last()).TeamSpace);

    [Then(@"^le changement est refusé : il manque « API : Modifier » dans ([a-z-]+)$")]
    public void ChangeMissing(string space) => Assert.Equal(space, Assert.IsType<ReaderMayNotChangeException>(outcomes.Last()).TeamSpace);

    [Then(@"^le changement est refusé : ([a-z-]+) n'est pas son espace$")]
    public void NotTheirSpace(string space) => Assert.Equal(space, Assert.IsType<NotATeamSpaceMemberException>(outcomes.Last()).TeamSpace);

    [Then("^" + Person + "lit les réglages (et peut|sans pouvoir) les changer$")]
    public async Task ReadsTheSettings(string role, string space, string changing)
    {
        var read = await ReadAsync(Named(role, space));
        Assert.Equal(("fr", changing == "et peut"), (read.Language, read.Manageable));
    }

    [Then("^" + Person + "lit le premier lancement (et peut|sans pouvoir) le refaire$")]
    public async Task ReadsTheSetup(string role, string space, string again)
    {
        var read = await new RetrieveTeamSetupUseCase(setups, Named(role, space)).RetrieveAsync(Payments, TestContext.Current.CancellationToken);
        Assert.Equal((false, again == "et peut"), (read.FirstLaunch, read.Manageable));
    }

    [Then("^" + Person + "ne lit pas les réglages$")]
    public Task DoesNotReadTheSettings(string role, string space) =>
        Assert.ThrowsAsync<NotATeamSpaceMemberException>(() => ReadAsync(Named(role, space)));

    private static SignedInUser Named(string role, string space) => role switch
    {
        "Lecteur" => SignedInUser.ReaderOf(space),
        "Contributeur" or "Contributrice" => SignedInUser.MemberOf(space),
        "Administratrice de l'instance et Contributrice" => SignedInUser.AdministratorAndMemberOf(space),
        _ => SignedInUser.ManagerOf(space),
    };

    private Task<SpaceSettingsViewModel> ReadAsync(SignedInUser user) =>
        new RetrieveSpaceSettingsUseCase(settings, user).HandleAsync(new RetrieveSpaceSettingsQuery(Payments), TestContext.Current.CancellationToken);

    private Task OpenAsync(SignedInUser user, TeamFolderEdit edit) =>
        new OpenTeamFolderPullRequestUseCase(ReadsOf(user), Sources(edit), new Wording(), forge, new PublishedEvents())
            .HandleAsync(new OpenTeamFolderPullRequestCommand(Payments, Opening(edit), new Reviewer("Inès")), TestContext.Current.CancellationToken);

    private static TeamFolderChangeId Opening(TeamFolderEdit edit) => new(edit, RepositoryBranch.Of(Forge.GitHub, OrderApi.Value, "main"));

    private static OpenTeamFolderSources ReadsOf(SignedInUser user) =>
        new(AdminBindings.DeclaredAndBound(AdminBindings.Settings(_ => new AllowedRepositories([OrderApi]))),
            new ProposalRepositoryOwners(new TeamSpaceRepositoryOwners(new NoOwners())), new French(), user);

    private TeamFolderRevisionSources Sources(TeamFolderEdit edit) =>
        new(new TeamSpaceFolderTexts(edit is SpaceSettingsEdit ? settings : folder), new TeamSpaceMemory(new NoDictionaries(), memory));

    /// <summary>Records what the use case refused, none when it did what it was asked; a refusal leaves no trace of the change.</summary>
    private async Task AttemptAsync(Func<Task> change, Func<bool> done)
    {
        var before = Trace();
        var refused = await Record.ExceptionAsync(change);
        outcomes.Add(refused);
        if (refused is null)
        {
            Assert.True(done(), "the change left its trace");
        }
        else
        {
            Assert.Equal(before, Trace());
        }
    }

    private (int PullRequests, int Values, int Setups) Trace() =>
        (forge.Opened().Count, memory.Memory(Payments).Entries.Count, bindings.Journaled().Count);

    private sealed class NoOwners : IInstanceBindings
    {
        public ValueTask<RepositoryOwners> OwnersAsync(CancellationToken cancellationToken) => ValueTask.FromResult(RepositoryOwners.None());
    }

    private sealed class French : IPullRequestLanguagesGateway
    {
        public ValueTask<Language> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => ValueTask.FromResult(Language.French);
    }

    private sealed class Wording : ITeamFolderWording
    {
        public string Title(Language language, string path) => "Modifier " + path;

        public string Body(Language language, string author, int addedLines, int removedLines) => "Modifié par " + author;

        public string Flagged(Language language, string path, string kind) => path + " (" + kind + ")";
    }
}
