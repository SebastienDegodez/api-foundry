using Foundry.UnitTest.ApiAssignments;
using Foundry.UnitTest.Authorization;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design;
using Foundry.Application.Shared;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Messages;
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.Catalogue;
using Foundry.UnitTest.NominalExamples;
using Reqnroll;

// Bindings of release-calendar.feature: the « Calendrier » panel of the « Changements » page at the use-case level
// (EP-003-S10, FR-305, NFR-03). A pass of the projection (ProjectCatalogueUseCase) reads the APIs of Microcks with their
// owner through the real API ownership rule and compares the version the pull request proposes, as api-changes.feature
// does, on the in-memory doubles of ProposedVersionSources (Microcks, the bindings, the forge, the store of the catalogue);
// the dates of the calendar are kept in the real file journal of the announcements, in a temporary directory. Inès of
// payments-team fixes the date (AnnounceServiceEndUseCase), Karim of checkout-team reads the panel (ReadApiCalendarUseCase).
// The panel and the refusal are written with the product's French labels (MessageBundle); the dates are read in UTC.
namespace Foundry.UnitTest.ReleaseCalendar;

[Binding]
[Scope(Tag = "release-calendar")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class ReleaseCalendarSteps : IDisposable
{
    private const string Day = "yyyy-MM-dd";
    private const string Time = "HH:mm";
    private const string PaymentsApi = "acme-payments";

    private static readonly MessageBundle French = MessageBundle.For(Language.French);

    private readonly ProposedVersionSources sources = new();
    private readonly PassTime clock = new();
    private readonly string directory = Path.Combine(Path.GetTempPath(), "foundry-calendar-" + Guid.NewGuid().ToString("N"));
    private readonly ProjectCatalogueUseCase project;
    private StalenessThreshold threshold = new(TimeSpan.FromDays(7));
    private ApiCalendarViewModel? opened;
    private string? refusal;

    public ReleaseCalendarSteps()
    {
        var shapes = new YamlContractShapes();
        project = new ProjectCatalogueUseCase(
            new DesignServedApiOwnerships(new OwnedApisOfDesign(new OwnedApis(sources, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources)), new InMemoryContractReader(), Assigned.Nothing))),
            new ProposedVersionSourcesReader(
                sources,
                new ContractGovernanceVersions(new ContractIdentities(shapes)),
                new TestDesignImportedContracts(new ImportedContractTextsOfDesign(sources)),
                new ContractGovernanceCompatibility(new ContractCompatibilities(shapes)),
                new ContractGovernanceAudits(new ImportedContractAudits(
                    new DesignImportedContractTexts(new ImportedContractTextsOfDesign(sources)), new YamlContractOutlines(),
                        new TeamAuditRuleChoices(new TeamSpaceAuditRules(sources)))),
                sources),
            sources,
            clock,
            NoProposedApis.Instance);
    }

    public void Dispose()
    {
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Given(@"^l'administrateur lie le dépôt « (\S+) » à (\S+)$")]
    public void TheAdministratorBindsTheRepository(string repository, string team) =>
        sources.Bind(new TeamBinding(new TeamSpaceId(team), new RepositoryScope(Forge.GitHub, repository)));

    [Given(@"^(\S+) v(\S+) importée dans Microcks le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2}) par l'importeur du dépôt « (\S+) »$")]
    public void AnApiImportedByTheImporterOf(string name, string version, string day, string time, string repository) =>
        sources.Import(
            new ImportedApi(ApiIdentity.Of(name, version), [Repository(repository)], []) { ImportedAt = At(day, time) },
            Reference(name, version));

    [Given(@"^la PR n°(\d+) ouverte sur le dépôt « (\S+) », de tête « (\w+) », modifie le fichier de contrat « (\S+) » pour proposer (\S+) v(\S+)$")]
    public void APullRequestProposesAVersion(int number, string repository, string head, string path, string name, string version) =>
        sources.Open(Repository(repository), number, head, path, Reference(name, version));

    [Given(@"^la PR n°(\d+) est fusionnée le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2})$")]
    public void APullRequestIsMerged(int number, string day, string time) =>
        sources.End(number, new PullRequestOutcome(PullRequestState.Merged, At(day, time)));

    [Given(@"^une passe du catalogue faite le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2})$")]
    public async Task APassOfTheCatalogue(string day, string time)
    {
        clock.Now = At(day, time);
        await project.HandleAsync(new ProjectCatalogueCommand(PassId.New()), TestContext.Current.CancellationToken);
    }

    // Microcks stops right after the last pass that succeeded; a pass is tried <days> days after it, fails and writes
    // nothing: the catalogue keeps the last pass that succeeded.
    [Given(@"^Microcks est arrêté depuis (\d+) jours quand une passe du catalogue est tentée$")]
    public async Task MicrocksIsStoppedAndAPassIsTried(int days)
    {
        sources.Stop();
        clock.Now += TimeSpan.FromDays(days);
        await Assert.ThrowsAsync<CatalogueMicrocksUnavailableException>(() => project.HandleAsync(new ProjectCatalogueCommand(PassId.New()), TestContext.Current.CancellationToken));
    }

    [Given(@"^le seuil d'ancienneté est de (\d+) jours$")]
    public void TheStalenessThresholdIs(int days) => threshold = new StalenessThreshold(TimeSpan.FromDays(days));

    [Given(@"^Inès, (Administratrice d'espace de \S+), fixe « v(\S+) servie jusqu'au (\d{4}-\d{2}-\d{2}) » le (\d{4}-\d{2}-\d{2})$")]
    public async Task InesFixesTheDate(string team, string version, string until, string day)
    {
        clock.Now = At(day, "09:00");
        await Announce(team, version, until);
    }

    [When(@"^Inès repousse la date au (\d{4}-\d{2}-\d{2}) le (\d{4}-\d{2}-\d{2})$")]
    public async Task InesMovesTheDate(string until, string day)
    {
        clock.Now = At(day, "09:00");
        await Announce("Administratrice d'espace de payments-team", OldVersion(), until);
    }

    [When(@"^Karim, (?:de )?((?:Lecteur de )?\S+), tente de modifier cette date au (\d{4}-\d{2}-\d{2}) le (\d{4}-\d{2}-\d{2})$")]
    public async Task KarimTriesToChangeTheDate(string team, string until, string day)
    {
        clock.Now = At(day, "09:00");
        try
        {
            await Announce(team, OldVersion(), until);
        }
        catch (ServiceEndReservedToOwnerTeamException refused)
        {
            refusal = French.Text(ServiceEndReservedToOwnerTeamException.Reason, refused.Api.Value);
        }
        catch (ApiManagementMissingException refused)
        {
            refusal = French.Text(ApiManagementMissingException.Reason, refused.TeamSpace);
        }
    }

    [When(@"^Karim, de (\S+), ouvre le panneau « Calendrier » de la page « Changements » d'(\S+) le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2})$")]
    public async Task KarimOpensThePanel(string team, string name, string day, string time)
    {
        clock.Now = At(day, time);
        opened = await PanelOf(name, team);
    }

    [Then(@"^le panneau « Calendrier » d'(\S+) affiche (?:toujours )?« (v\S+ servie jusqu'au .+) »$")]
    public async Task ThePanelOfShowsTheServiceEnd(string name, string shown)
    {
        opened = await PanelOf(name, "checkout-team");
        Assert.Equal(shown, ServiceEndText(opened));
    }

    [Then(@"^le panneau « Calendrier » dit à Karim, (?:de )?((?:Lecteur de )?\S+), qu'il lui manque « API : Gérer » dans (\S+)$")]
    public async Task ThePanelNamesTheMissingRight(string person, string team) => Assert.Equal(team, (await PanelOf(PaymentsApi, person)).MissingRightIn);

    [Then(@"^à côté de la date, le panneau affiche « (modifiée le .+) »$")]
    public void ThePanelShowsWhoChangedTheDate(string shown)
    {
        var old = Opened().OldVersion;
        Assert.Equal(shown, old is { ChangedAt: { } at, ChangedBy: { } team } ? French.Text("ui.calendar.changed", Text(at, Day), team) : "aucune modification");
    }

    [Then(@"^la modification est refusée avec « (.+) »$")]
    public void TheChangeIsRefusedWith(string reason) => Assert.StartsWith(reason, refusal ?? "acceptée");

    [Then(@"^le panneau affiche « (v\S+ (?:disponible|pas encore disponible) sur le mock.*) »$")]
    public void ThePanelShowsTheAvailability(string shown) => Assert.Equal(shown, AvailabilityText(Opened()));

    [Then(@"^l'information porte « (vérifié le .+) »$")]
    public void TheInformationIsDated(string shown) =>
        Assert.Equal(shown, Opened().VerifiedAt is { } verified ? French.Text("ui.calendar.verified", Text(verified, Day), Text(verified, Time)) : "jamais vérifié");

    [Then(@"^aucune date de disponibilité n'est affichée$")]
    public void NoAvailabilityDateIsShown()
    {
        var version = Assert.IsType<NewVersionViewModel>(Opened().NewVersion);
        Assert.Null(version.AvailableSince);
    }

    [Then(@"^le panneau porte la mention « (.+) »$")]
    public void ThePanelIsMarked(string mention) => Assert.Equal(mention, Opened().Stale ? French.Text("ui.calendar.stale") : "fraîche");

    private async Task Announce(string team, string version, string until) =>
        await new AnnounceServiceEndUseCase(sources, Journal(), clock, SignedInUser.Described(team)).HandleAsync(new AnnounceServiceEndCommand(
            new AnnouncementId(Guid.NewGuid()), new ApiName(PaymentsApi), new ServiceEnd(new ApiVersion(version), Date(until))), TestContext.Current.CancellationToken);

    private Task<ApiCalendarViewModel> PanelOf(string name, string team) =>
        new ReadApiCalendarUseCase(sources, Journal(), threshold, clock, SignedInUser.Described(team)).HandleAsync(new ReadApiCalendarQuery(new ApiName(name)), TestContext.Current.CancellationToken);

    private FileServiceEndJournal Journal() => new(directory);

    private ApiCalendarViewModel Opened() => opened ?? throw new InvalidOperationException("Karim has not opened the « Calendrier » panel");

    /// <summary>The version in force the comparison of the background compares: the one whose end of service is announced.</summary>
    private static string OldVersion() => "2.4.1";

    private static string ServiceEndText(ApiCalendarViewModel panel) =>
        panel.OldVersion is { ServedUntil: { } until } old
            ? French.Text("ui.calendar.servedUntil", "v" + old.Version, until.ToString(Day, CultureInfo.InvariantCulture))
            : "aucune date de fin de service";

    private static string AvailabilityText(ApiCalendarViewModel panel) => panel.NewVersion switch
    {
        { AvailableSince: { } since } version => French.Text("ui.calendar.available", "v" + version.Version, Text(since, Day)),
        { } version => French.Text("ui.calendar.notAvailable", "v" + version.Version),
        _ => "aucune nouvelle version",
    };

    private static RepositoryName Repository(string named) => new(Forge.GitHub, named);

    private static string Reference(string name, string version) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ApiChanges", "reference", $"{name}-{version}.yaml"));

    private static DateTimeOffset At(string day, string time) =>
        DateTimeOffset.ParseExact(day + " " + time, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    private static DateOnly Date(string day) => DateOnly.ParseExact(day, Day, CultureInfo.InvariantCulture);

    private static string Text(DateTimeOffset at, string format) => at.ToUniversalTime().ToString(format, CultureInfo.InvariantCulture);
}
