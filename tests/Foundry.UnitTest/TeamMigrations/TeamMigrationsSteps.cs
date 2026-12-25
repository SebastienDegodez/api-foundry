using Foundry.UnitTest.ApiAssignments;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Messages;
using Foundry.Infrastructure.TeamContext;
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.Catalogue;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.NominalExamples;
using Reqnroll;

// Bindings of team-migrations.feature: the teams migrated to the new version of an API at the use-case level (EP-003-S11,
// FR-305, FR-303, NFR-02). A pass of the projection (ProjectCatalogueUseCase) compares the version the pull request
// proposes, as release-calendar.feature does, on the in-memory doubles of ProposedVersionSources; the next step of the same
// pass (ProjectVersionCallsUseCase) reads the calls Test design counted in the window through the port of the catalogue,
// here the counts of the scenario (CountedCalls); the services and the subscriptions of each team are the real files of
// the team spaces, in a temporary directory, read through the real adapter of Team context. Inès of payments-team, the
// owner team, and Karim of checkout-team read the panel (ReadTeamMigrationsUseCase) as their identity states their teams.
// The panel is written with the product's French labels (MessageBundle); the dates are read in UTC.
namespace Foundry.UnitTest.TeamMigrations;

[Binding]
[Scope(Tag = "team-migrations")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class TeamMigrationsSteps : IDisposable
{
    private const string Day = "yyyy-MM-dd";
    private const string Time = "HH:mm";
    private const string PaymentsApi = "acme-payments";
    private const string DefaultOperation = "POST /refunds";

    private static readonly MessageBundle French = MessageBundle.For(Language.French);

    private readonly ProposedVersionSources sources = new();
    private readonly PassTime clock = new();
    private readonly CountedCalls traffic = new();
    private readonly DirectoryInfo teamSpaces = Directory.CreateTempSubdirectory("foundry-team-migrations-");
    private readonly ProjectCatalogueUseCase project;
    private readonly HashSet<string> carryingIban = [];
    private TeamMigrationsViewModel? opened;

    public TeamMigrationsSteps()
    {
        project = ProjectionOf(sources, clock);
    }

    /// <summary>A pass of the catalogue on these sources, comparing the versions their pull requests propose, at that clock.</summary>
    internal static ProjectCatalogueUseCase ProjectionOf(ProposedVersionSources sources, PassTime clock)
    {
        var shapes = new YamlContractShapes();
        return new ProjectCatalogueUseCase(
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

    public void Dispose() => teamSpaces.Delete(recursive: true);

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

    /// <summary>Each team space declares its service in its <c>.foundry/services.yaml</c> (Q5).</summary>
    [Given(@"^(\S+) déclare (\S+), (\S+) (\S+), (\S+) (\S+), (\S+) (\S+) et (\S+) (\S+)$")]
    public void TheTeamsDeclareTheirServices(string t1, string s1, string t2, string s2, string t3, string s3, string t4, string s4, string t5, string s5)
    {
        foreach (var (team, service) in new[] { (t1, s1), (t2, s2), (t3, s3), (t4, s4), (t5, s5) })
        {
            Write(team, "services.yaml", $"services:\n  - {service}\n");
        }
    }

    [Given(@"^(\S+) est abonnée à (\S+)$")]
    public void ATeamIsSubscribed(string team, string api) =>
        Write(team, "subscriptions.yaml", $"subscriptions:\n  - api: {api}\n    declaredAt: '2026-12-01T08:00:00Z'\n");

    [Given(@"^les appels de (\S+) portent le champ iban$")]
    public void TheCallsOfCarryIban(string service) => carryingIban.Add(service);

    /// <summary>
    /// A pass of the projection at that moment: the catalogue, then the calls of each version by calling service, as Test
    /// design counted them in the window that ends at the pass (the rows of the scenario, each under the operation it names,
    /// <c>POST /refunds</c> by default).
    /// </summary>
    [Given(@"^le trafic de recette d'(\S+) compté par une passe du catalogue le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2}) :$")]
    public async Task TheTrafficCountedByAPass(string name, string day, string time, DataTable rows)
    {
        clock.Now = At(day, time);
        traffic.Counted = [.. rows.Rows
            .GroupBy(row => row["version"])
            .Select(version => new ObservedApiTraffic(ApiIdentity.Of(name, version.Key), [.. version
                .GroupBy(row => row.TryGetValue("opération", out var operation) ? operation : DefaultOperation)
                .Select(operation => Observed(operation.Key, [.. operation]))]))];
        await project.HandleAsync(new ProjectCatalogueCommand(PassId.New()), TestContext.Current.CancellationToken);
        await new ProjectVersionCallsUseCase(sources, traffic).HandleAsync(new ProjectVersionCallsCommand(PassId.New()), TestContext.Current.CancellationToken);
    }

    [When(@"^(?:Inès|Karim), de (\S+), ouvre le panneau « Calendrier » de la page « Changements » d'(\S+)$")]
    public async Task SomeoneOpensThePanel(string team, string name) => opened = await PanelOf(name, team);

    [When(@"^Inès, de (\S+), ouvre le détail des équipes restantes d'(\S+)$")]
    public async Task InesOpensTheRemainingTeams(string team, string name) => opened = await PanelOf(name, team);

    [Then(@"^le panneau affiche « (\d+ / \d+ équipes migrées · vérifié le .+) »$")]
    public void ThePanelShowsTheCount(string shown) => Assert.Equal(shown, CountText(Opened()));

    [Then(@"^(.+\)) sont listées comme restant sur l'ancienne version$")]
    public void TheRemainingTeamsAre(string shown) => Assert.Equal(shown, Listed(Remaining().Select(TeamText)));

    [Then(@"^(.+) sont listées comme restant sur v(\S+)$")]
    public void TheTeamsRemainOn(string shown, string version)
    {
        var expected = shown.Replace(" et ", ", ", StringComparison.Ordinal).Split(", ").Order(StringComparer.Ordinal);
        Assert.Equal(version, Opened().OldVersion);
        Assert.Equal(expected, Remaining().Select(team => team.Team).Order(StringComparer.Ordinal));
        Assert.All(Remaining(), team => Assert.True(team.Services.Sum(service => service.OldCalls) > 0));
    }

    [Then(@"^aucune valeur de champ ni corps de requête du trafic n'est montré$")]
    public void NoValueIsShown()
    {
        var json = JsonSerializer.Serialize(Opened());
        Assert.DoesNotContain("iban", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("body", json, StringComparison.OrdinalIgnoreCase);
    }

    [Then(@"^(\S+) ne figure plus parmi les équipes restantes$")]
    public void ATeamIsNoLongerRemaining(string team) => Assert.DoesNotContain(team, Remaining().Select(remaining => remaining.Team));

    [Then(@"^(\S+) est listée parmi les équipes restantes avec « (.+) »$")]
    public void ATeamIsRemainingWith(string team, string calls) =>
        Assert.Equal(calls, CallsText(Assert.Single(Assert.Single(Remaining(), remaining => remaining.Team == team).Services)));

    [Then(@"^aucune équipe restante n'est nommée$")]
    public void NoRemainingTeamIsNamed()
    {
        Assert.Null(Opened().Remaining);
        Assert.Null(Opened().SilentTeams);
    }

    [Then(@"^(\S+) est montrée « (.+) »$")]
    public void ATeamIsShownApart(string team, string mention)
    {
        Assert.Equal(1, Opened().Silent);
        Assert.Equal([team], Opened().SilentTeams ?? []);
        Assert.Equal(mention, French.Text("ui.calendar.migrations.silent"));
    }

    private ObservedOperationTraffic Observed(string operation, IReadOnlyList<DataTableRow> rows)
    {
        var callers = rows.Select(row => new ObservedCallerTraffic(row["service"], Number(row["appels"]))).ToList();
        var calls = callers.Sum(caller => caller.Calls);
        var iban = callers.Where(caller => carryingIban.Contains(caller.Caller)).Sum(caller => caller.Calls);
        return new ObservedOperationTraffic(operation, calls, iban > 0 ? [new ObservedFieldTraffic("iban", iban)] : []) { Callers = callers };
    }

    private Task<TeamMigrationsViewModel> PanelOf(string name, string team) =>
        new ReadTeamMigrationsUseCase(sources, Teams(), SignedInUser.MemberOf(team))
            .HandleAsync(new ReadTeamMigrationsQuery(new ApiName(name)), TestContext.Current.CancellationToken);

    private TeamContextConsumerTeams Teams() => new(
        new TeamSpaceServices(new FileSystemTeamServices(teamSpaces.FullName)),
        new TeamSpaceSubscriptions(new FileSystemTeamSubscriptions(teamSpaces.FullName)));

    private void Write(string team, string file, string content)
    {
        var folder = Directory.CreateDirectory(Path.Combine(teamSpaces.FullName, team, ".foundry"));
        File.WriteAllText(Path.Combine(folder.FullName, file), content);
    }

    private TeamMigrationsViewModel Opened() => opened ?? throw new InvalidOperationException("nobody opened the « Calendrier » panel");

    private IReadOnlyList<RemainingTeamViewModel> Remaining() => Opened().Remaining ?? [];

    private static string CountText(TeamMigrationsViewModel panel) =>
        French.Text("ui.calendar.migrations.count", panel.Migrated, panel.Total) + " · " +
        (panel.VerifiedAt is { } verified ? French.Text("ui.calendar.verified", Text(verified, Day), Text(verified, Time)) : "jamais vérifié");

    private string TeamText(RemainingTeamViewModel team) =>
        team.Team + " (" + string.Join(", ", team.Services.Select(service => service.Service + ", " + CallsText(service))) + ")";

    private string CallsText(ServiceCallsViewModel service) => string.Join(" · ", new[]
    {
        (service.OldCalls, Opened().OldVersion),
        (service.NewCalls, Opened().NewVersion),
    }.Where(calls => calls.Item1 > 0).Select(calls => French.Text("ui.calendar.migrations.calls", calls.Item1, "v" + calls.Item2)));

    private static string Listed(IEnumerable<string> texts)
    {
        var all = texts.ToList();
        return all.Count < 2 ? string.Concat(all) : string.Join(", ", all[..^1]) + " et " + all[^1];
    }

    private static int Number(string written) => int.Parse(written.Replace(" ", string.Empty, StringComparison.Ordinal), CultureInfo.InvariantCulture);

    private static RepositoryName Repository(string named) => new(Forge.GitHub, named);

    internal static string Reference(string name, string version) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ApiChanges", "reference", $"{name}-{version}.yaml"));

    private static DateTimeOffset At(string day, string time) =>
        DateTimeOffset.ParseExact(day + " " + time, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    private static string Text(DateTimeOffset at, string format) => at.ToUniversalTime().ToString(format, CultureInfo.InvariantCulture);

    /// <summary>The calls Test design counted in the window that ends at the pass, as the scenario gives them.</summary>
    private sealed class CountedCalls : IOperationTrafficGateway
    {
        public IReadOnlyList<ObservedApiTraffic> Counted { get; set; } = [];

        public ValueTask<IReadOnlyList<ObservedApiTraffic>> CountedUntilAsync(DateTimeOffset pass, CancellationToken cancellationToken) => ValueTask.FromResult(Counted);
    }
}
