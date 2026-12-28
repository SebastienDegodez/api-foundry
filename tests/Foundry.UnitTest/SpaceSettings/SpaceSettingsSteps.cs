using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Proposal;
using Foundry.Infrastructure.Proposal;
using Foundry.UnitTest.TeamFolderEditing;
using Foundry.Infrastructure.Proposals;
using Foundry.Infrastructure.TeamContext;
// Bindings of space-settings.feature: Karim's team folder held as texts in memory, the settings read through Team context
// (RetrieveSpaceSettings) and changed through the team folder circuit of Proposal and decision (PreviewTeamFolderChange,
// OpenTeamFolderPullRequest) with an in-memory forge recording each pull request. Scenario names start with their number
// (S1_, S2_).
using Foundry.Application.Proposal;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.UnitTest.TeamContext;
using Reqnroll;
using static Foundry.Application.Proposal.DeliveryPreviewViewModel;

namespace Foundry.UnitTest.SpaceSettings;

[Binding]
public sealed class SpaceSettingsSteps
{
    private static readonly TeamSpaceId KarimTeam = new("payments-team");
    private static readonly Reviewer Karim = new("Karim");
    private const string Head = "seed: 4211\n";
    private const string Tail = "confidenceThreshold: 0.80\nrepositories:\n  github:\n    - payments/order-api\n";
    private static readonly Dictionary<string, RetentionBound> Bounds = new()
    {
        ["au plus 30"] = RetentionBound.Maximum,
        ["au moins 1"] = RetentionBound.Minimum,
        ["de 1 à 30"] = RetentionBound.Range,
    };

    private static readonly SignedInUser Administrator = SignedInUser.ManagerOf(KarimTeam.Value);

    private readonly InMemorySpaceFolder folder = new();
    private readonly RecordingForge forge = new();
    private readonly RetrieveSpaceSettingsUseCase retrieveSettings;
    private readonly PreviewTeamFolderChangeUseCase previewChange;
    private readonly OpenTeamFolderPullRequestUseCase openPullRequest;
    private readonly RetrieveOpenedTeamFolderPullRequestUseCase retrieveOpened;
    private readonly List<Exception> refusals = [];

    private string configuration = "";
    private SpaceSettingsViewModel? settings;
    private TeamFolderChangePreviewViewModel? preview;

    public SpaceSettingsSteps()
    {
        List<TeamBinding> bindings = [new(KarimTeam, new RepositoryScope(Forge.GitHub, "payments/order-api"))];
        IProposalRepositoryReads reads = new RepositoryReads(new TeamRepositoryReads(
            AdminBindings.Settings(teamSpace => KarimTeam.Equals(teamSpace)
                ? new AllowedRepositories([new RepositoryName(Forge.GitHub, "payments/order-api")])
                : AllowedRepositories.None()),
            AdminBindings.Bindings(teamSpace => new BoundRepositories(bindings
                .Where(binding => binding.TeamSpace.Equals(teamSpace)).Select(binding => binding.Scope)))));
        ITeamFolderRevisionSources revise = TeamFolderReads.Of(folder);
        retrieveSettings = new RetrieveSpaceSettingsUseCase(folder, Administrator);
        previewChange = new PreviewTeamFolderChangeUseCase(revise, new FrenchPullRequests(), new FrenchTeamFolderWording(), Administrator);
        openPullRequest = new OpenTeamFolderPullRequestUseCase(
            new OpenTeamFolderSources(reads,
                new ProposalRepositoryOwners(new TeamSpaceRepositoryOwners(new FixedOwners(new RepositoryOwners(bindings)))),
                new FrenchPullRequests(), Administrator),
            revise, new FrenchTeamFolderWording(), forge, new PublishedEvents());
        retrieveOpened = new RetrieveOpenedTeamFolderPullRequestUseCase(revise, forge, Contributor.OfTheTeam);
    }

    [Given(@"^la configuration de l'espace de Karim avec la langue « ([^»]+) » et une rétention de (\d+) jours$")]
    public void TheConfigurationWithLanguageAndRetention(string language, int days) =>
        Store(Head + "prLanguage: " + language + "\n" + "traffic:\n  retentionDays: " + days + "\n" + Tail);

    [Given(@"^la configuration de l'espace de Karim sans langue ni rétention$")]
    public void TheConfigurationWithoutLanguageNorRetention() => Store(Head + Tail);

    [When(@"^Karim ouvre les Réglages$")]
    public async Task KarimOpensTheSettings()
    {
        settings = await retrieveSettings.HandleAsync(new RetrieveSpaceSettingsQuery(KarimTeam), TestContext.Current.CancellationToken);
    }

    [When(@"^Karim passe la rétention à « ([^»]+) » et prévisualise la PR$")]
    public async Task KarimChangesTheRetentionAndPreviews(string days) =>
        preview = await AttemptAsync(() => previewChange.HandleAsync(new PreviewTeamFolderChangeQuery(KarimTeam, new SpaceSettingsEdit(null, days), Karim), TestContext.Current.CancellationToken));

    [When(@"^Karim passe la rétention à « ([^»]+) » et ouvre la PR sur la branche « ([^»]+) » du dépôt « ([^»]+) »$")]
    public async Task KarimChangesTheRetentionAndOpens(string days, string branch, string repository) =>
        await Open(new SpaceSettingsEdit(null, days), branch, repository);

    [When(@"^Karim passe la langue à « ([^»]+) » et ouvre la PR sur la branche « ([^»]+) » du dépôt « ([^»]+) »$")]
    public async Task KarimChangesTheLanguageAndOpens(string language, string branch, string repository) =>
        await Open(new SpaceSettingsEdit(language, null), branch, repository);

    [When(@"^Karim passe la langue à « ([^»]+) » et la rétention à « ([^»]+) » et ouvre la PR sur la branche « ([^»]+) » du dépôt « ([^»]+) »$")]
    public async Task KarimChangesBothAndOpens(string language, string days, string branch, string repository) =>
        await Open(new SpaceSettingsEdit(language, days), branch, repository);

    [Then(@"^la langue des PR et rapports affichée est « ([^»]+) »$")]
    public void TheLanguageShownIs(string language)
    {
        Assert.Equal(language, settings!.Language);
        Assert.True(settings.LanguageValid);
    }

    [Then(@"^la rétention affichée est de (\d+) jours, (valide|invalide), entre (\d+) et (\d+) jours$")]
    public void TheRetentionShownIs(string days, string validity, int minimum, int maximum)
    {
        Assert.Equal(days, settings!.RetentionDays);
        Assert.Equal(validity == "valide", settings.RetentionValid);
        Assert.Equal(minimum, settings.RetentionMinimum);
        Assert.Equal(maximum, settings.RetentionMaximum);
    }

    [Then(@"^la prévisualisation des réglages modifie le seul fichier « ([^»]+) »$")]
    public void ThePreviewChangesTheOnlyFile(string path)
    {
        Assert.True(preview is not null, "refused: " + string.Join(", ", refusals));
        Assert.Equal(path, preview.Path);
    }

    [Then(@"^elle retire la seule ligne « ([^»]+) » et ajoute la seule ligne « ([^»]+) »$")]
    public void ItReplacesTheOnlyLine(string removed, string added)
    {
        Assert.Equal([removed], Lines(LineKind.Removed));
        Assert.Equal([added], Lines(LineKind.Added));
    }

    [Then(@"^elle ajoute les seules lignes « ([^»]+) » et « ([^»]+) » à la fin du fichier$")]
    public void ItAddsTheOnlyLinesAtTheEnd(string first, string second)
    {
        Assert.Empty(Lines(LineKind.Removed));
        Assert.Equal([first, second], Lines(LineKind.Added));
        var diff = preview!.Diff;
        Assert.Equal([first, second], diff.Skip(diff.Count - 2).Select(line => line.Text));
    }

    [Then(@"^rien n'est écrit tant que Karim n'ouvre pas la PR$")]
    public void NothingIsWritten()
    {
        Assert.Equal(configuration, folder.ConfigurationTextOf(KarimTeam));
        Assert.Empty(forge.Opened());
    }

    [Then(@"^une PR des réglages est ouverte sur « ([^»]+) » avec le seul fichier « ([^»]+) »$")]
    public void APullRequestIsOpenedWithTheOnlyFile(string repository, string path)
    {
        var delivery = OnlyDelivery();
        Assert.Equal(new RepositoryName(Forge.GitHub, repository), delivery.Base().Repository);
        Assert.Equal([path], delivery.Files().Paths());
    }

    [Then(@"^ce fichier porte « ([^»]+) » et « ([^»]+) », ses autres lignes inchangées$")]
    public void TheFileHoldsBothLines(string language, string retention)
    {
        var file = OnlyDelivery().Files().First();
        Assert.Equal(configuration.Replace("prLanguage: fr\n", language + "\n", StringComparison.Ordinal)
            .Replace("  retentionDays: 30\n", retention + "\n", StringComparison.Ordinal), file.Content);
    }

    [Then(@"^la rétention « ([^»]+) » est refusée en nommant la borne « ([^»]+) »$")]
    public void TheRetentionIsRefusedNamingTheBound(string days, string bound)
    {
        Assert.True(refusals.Count == 1, "refusals: " + string.Join(", ", refusals));
        var refused = Assert.IsType<RetentionDaysInvalidException>(refusals[0]);
        Assert.Equal(days, refused.Text);
        Assert.Equal(Bounds[bound], refused.Bound);
    }

    [Then(@"^la langue « ([^»]+) » est refusée$")]
    public void TheLanguageIsRefused(string language)
    {
        Assert.True(refusals.Count == 1, "refusals: " + string.Join(", ", refusals));
        var refused = Assert.IsType<PullRequestLanguageNotSupportedException>(refusals[0]);
        Assert.Equal(language, refused.Language);
    }

    [Then(@"^le dépôt « ([^»]+) » n'est pas atteint$")]
    public void TheRepositoryIsNotReached(string repository)
    {
        Assert.True(refusals.Count == 1, "refusals: " + string.Join(", ", refusals));
        var notFound = Assert.IsType<ForgeRepositoryNotFoundException>(refusals[0]);
        Assert.Equal(repository, notFound.Base.Repository.Value);
    }

    [Then(@"^aucune PR des réglages n'est préparée$")]
    public void NoPullRequestIsPrepared()
    {
        Assert.Null(preview);
        Assert.Empty(forge.Opened());
    }

    private void Store(string text)
    {
        configuration = text;
        folder.Configure(KarimTeam, text);
    }

    private async Task Open(SpaceSettingsEdit edit, string branch, string repository) =>
        await AttemptAsync(() => OpenedAsync(KarimTeam, edit, Karim,
            RepositoryBranch.Of(Forge.GitHub, repository, branch)));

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

    private sealed class FixedOwners(RepositoryOwners owners) : IInstanceBindings
    {
        public ValueTask<RepositoryOwners> OwnersAsync(CancellationToken cancellationToken) => ValueTask.FromResult(owners);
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
