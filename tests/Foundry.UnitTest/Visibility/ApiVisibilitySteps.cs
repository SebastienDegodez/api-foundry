using Foundry.UnitTest.ApiAssignments;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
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
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;
using Foundry.UnitTest.NominalExamples;
using Reqnroll;

// Bindings of api-visibility.feature: the visibility of an API at the use-case level (A5.2, principle 7). A pass of the
// projection (ProjectCatalogueUseCase) reads acme-payments with its owner through the real API ownership rule, on the
// in-memory doubles of ProposedVersionSources; the decisions are kept in the real file journal, in a temporary directory.
// Inès chooses the visibility (ChooseApiVisibilityUseCase) and reads it (ReadApiVisibilityUseCase), through the adapter the host
// wires (VisibleKeptCatalogue), so that a private API stays readable by its owner team alone. The journal and the
// refusals are written with the product's French labels (MessageBundle); the dates are read in UTC.
namespace Foundry.UnitTest.Visibility;

[Binding]
[Scope(Tag = "api-visibility")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class ApiVisibilitySteps : IDisposable
{
    private const string Day = "yyyy-MM-dd";

    private static readonly MessageBundle French = MessageBundle.For(Language.French);

    private readonly ProposedVersionSources sources = new();
    private readonly PassTime clock = new();
    private readonly string directory = Path.Combine(Path.GetTempPath(), "foundry-visibility-" + Guid.NewGuid().ToString("N"));
    private readonly ProjectCatalogueUseCase project;
    private string? refusal;

    public ApiVisibilitySteps()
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
            new ImportedApi(ApiIdentity.Of(name, version), [new RepositoryName(Forge.GitHub, repository)], []) { ImportedAt = At(day, time) },
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Catalogue", "reference", "api-catalogue", $"{name}-{version}.yaml")));

    [Given(@"^une passe du catalogue faite le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2})$")]
    public async Task APassOfTheCatalogue(string day, string time)
    {
        clock.Now = At(day, time);
        await project.HandleAsync(new ProjectCatalogueCommand(PassId.New()), TestContext.Current.CancellationToken);
    }

    [Given(@"^Inès, Administratrice d'espace de (\S+) et administratrice de l'instance, rend (\S+) (publique|interne|privée) le (\d{4}-\d{2}-\d{2})$")]
    [When(@"^Inès, Administratrice d'espace de (\S+) et administratrice de l'instance, rend (\S+) (publique|interne|privée) le (\d{4}-\d{2}-\d{2})$")]
    public Task InesTheAdministratorChooses(string team, string name, string visibility, string day) =>
        Choose(new SignedInUser([new TeamSpaceId(team)], administrator: true) { Manages = true }, name, visibility, day);

    [When(@"^Inès, Administratrice d'espace de (\S+), rend (\S+) (publique|interne|privée) le (\d{4}-\d{2}-\d{2})$")]
    public Task InesChooses(string team, string name, string visibility, string day) =>
        Choose(SignedInUser.ManagerOf(team), name, visibility, day);

    [When(@"^(Inès|Karim), (?:de )?((?:Lecteur de |Administratrice d'espace de )?\S+), tente de rendre (\S+) (publique|interne|privée) le (\d{4}-\d{2}-\d{2})$")]
    public async Task SomeoneTriesToChoose(string person, string team, string name, string visibility, string day)
    {
        try
        {
            await Choose(SignedInUser.Described(team), name, visibility, day, person);
        }
        catch (VisibilityReservedToOwnerTeamException refused)
        {
            refusal = French.Text(VisibilityReservedToOwnerTeamException.Reason, refused.Api.Value);
        }
        catch (ApiManagementMissingException refused)
        {
            refusal = French.Text(ApiManagementMissingException.Reason, refused.TeamSpace);
        }
        catch (NotAnAdministratorException)
        {
            refusal = French.Text(NotAnAdministratorException.Reason);
        }
    }

    [When(@"^Karim, de (\S+), ouvre la visibilité d'(\S+)$")]
    public async Task KarimOpensTheVisibility(string team, string name)
    {
        try
        {
            await VisibilityOf(name, team);
        }
        catch (ApiNotInCatalogueException refused)
        {
            refusal = French.Text(ApiNotInCatalogueException.Reason, refused.Api.Value);
        }
    }

    [Then(@"^(?:Inès|Karim), (Administratrice d'espace de \S+), peut changer la visibilité d'(\S+) pour (\S+)$")]
    public async Task SomeoneMayChange(string team, string name, string owner) => Assert.Equal(owner, (await VisibilityOf(name, team)).Team);

    [Then(@"^(?:Inès|Karim), (?:de )?((?:Lecteur de |Administratrice d'espace de )?\S+), ne peut pas changer la visibilité d'(\S+)$")]
    public async Task SomeoneMayNotChange(string team, string name) => Assert.Null((await VisibilityOf(name, team)).Team);

    [Then(@"^la page dit à Karim, (?:de )?((?:Lecteur de )?\S+), qu'il lui manque « API : Gérer » dans (\S+)$")]
    public async Task ThePageNamesTheMissingRight(string person, string team) => Assert.Equal(team, (await VisibilityOf("acme-payments", person)).MissingRightIn);

    [Then(@"^la page ne dit à Karim, (.+), aucun droit manquant$")]
    public async Task ThePageNamesNoMissingRight(string person) => Assert.Null((await VisibilityOf("acme-payments", person)).MissingRightIn);

    [Then(@"^la lecture est refusée avec « (.+) »$")]
    public void TheReadingIsRefusedWith(string reason) => Assert.Equal(reason, refusal ?? "lue");

    [Then(@"^la visibilité affichée est « (.+) »$")]
    public async Task TheVisibilityShownIs(string shown) =>
        Assert.Equal(shown, Label((await VisibilityOf("acme-payments", "payments-team")).Visibility));

    [Then(@"^le journal de visibilité d'(\S+) est vide$")]
    public async Task TheJournalIsEmpty(string name) => Assert.Empty((await VisibilityOf(name, "payments-team")).Decisions);

    [Then(@"^le journal de visibilité d'(\S+) affiche « (.+) »$")]
    public async Task TheJournalShows(string name, string shown) =>
        Assert.Equal(shown, DecisionText((await VisibilityOf(name, "payments-team")).Decisions[0]));

    [Then(@"^le journal de visibilité d'(\S+) compte (\d+) décisions$")]
    public async Task TheJournalCounts(string name, int count) => Assert.Equal(count, (await VisibilityOf(name, "payments-team")).Decisions.Count);

    [Then(@"^le changement est refusé avec « (.+) »$")]
    public void TheChangeIsRefusedWith(string reason) => Assert.StartsWith(reason, refusal ?? "accepté");

    private async Task Choose(IUserAuthorization user, string name, string visibility, string day, string person = "Inès")
    {
        clock.Now = At(day, "09:00");
        await new ChooseApiVisibilityUseCase(new VisibleKeptCatalogue(sources, Journal()), Journal(), clock, user).HandleAsync(
            new ChooseApiVisibilityCommand(new VisibilityDecisionId(Guid.NewGuid()), new ApiName(name), VisibilityNamed(visibility), person),
            TestContext.Current.CancellationToken);
    }

    private Task<ApiVisibilityViewModel> VisibilityOf(string name, string team) =>
        new ReadApiVisibilityUseCase(new VisibleKeptCatalogue(sources, Journal()), Journal(), SignedInUser.Described(team)).HandleAsync(new ReadApiVisibilityQuery(new ApiName(name)), TestContext.Current.CancellationToken);

    private FileVisibilityJournal Journal() => new(directory);

    private static ApiVisibility VisibilityNamed(string named) => named switch
    {
        "publique" => ApiVisibility.Public,
        "privée" => ApiVisibility.Private,
        _ => ApiVisibility.Internal,
    };

    private static string Label(ApiVisibility visibility) => French.Text(visibility switch
    {
        ApiVisibility.Public => "ui.visibility.public",
        ApiVisibility.Private => "ui.visibility.private",
        _ => "ui.visibility.internal",
    });

    private static string DecisionText(VisibilityDecisionViewModel decision) => French.Text(
        "ui.visibility.decision", decision.Person, decision.At.ToUniversalTime().ToString(Day, CultureInfo.InvariantCulture),
        Label(decision.From).ToLower(CultureInfo.GetCultureInfo("fr")), Label(decision.To).ToLower(CultureInfo.GetCultureInfo("fr")));

    private static DateTimeOffset At(string day, string time) =>
        DateTimeOffset.ParseExact(day + " " + time, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
}
