// Bindings of operation-api-card.feature: the card of an API on the page of one of its operations, and the fields the
// version in force added, at the use-case level (EP-001-S23, FR-102, FR-301, NFR-03). A pass of the projection
// (ProjectCatalogueUseCase, then ProjectApiOperationsUseCase) reads the APIs of Microcks with their owner and their bound
// repositories through the real API ownership rule, the pull requests open on the bound repositories, compares their
// proposed version with the version in force through diff.classifier v1 (the real shape reader on the reference contracts
// of tests/Resources/reference/api-changes/), and keeps beside the catalogue the operations of each version in force;
// Karim reads the page of an operation (ReadApiOperationUseCase). By the test placement rules of the repository
// (AGENTS.md: Foundry.UnitTest runs no container), Microcks, the bindings, the forge and the stores are the in-memory
// doubles of ProposedVersionSources and CatalogueSources; the clock of each pass is fixed by its step. The dates are
// read in UTC.
using Foundry.UnitTest.ApiAssignments;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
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
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.Authorization;
using Reqnroll;

namespace Foundry.UnitTest.Catalogue;

[Binding]
[Scope(Tag = "operation-api-card")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class OperationApiCardSteps
{
    private const string Day = @"(\d{4}-\d{2}-\d{2})";
    private const string Time = @"(\d{2}:\d{2})";

    // What a step says a proposed version changes: the reference contract that changes exactly that.
    private static readonly Dictionary<string, string> Proposals = new()
    {
        ["acme-payments v3.0.0, qui retire reason de la réponse de refunds.create, ajoute metadata, facultatif, à sa requête et ajoute la valeur PARTIALLY_REFUNDED à l'énumération status de refunds.get"] = "acme-payments-3.0.0.yaml",
    };

    private readonly ProposedVersionSources sources = new();
    private readonly CatalogueSources operations = new();
    private readonly PassTime clock = new();
    private readonly ProjectCatalogueUseCase project;
    private readonly ProjectApiOperationsUseCase projectOperations;
    private ApiOperationViewModel? page;

    public OperationApiCardSteps()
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
        projectOperations = new ProjectApiOperationsUseCase(
            sources,
            new PublishedContractTexts(
                new ImportedContractTextsOfDesign(sources), new ContractOperationsDescriptions(new YamlContractDescriptions()), new EventOperationsOfDesign(operations)),
            operations,
            operations,
            NoExampleRequests.Instance);
    }

    [Given(@"^l'administrateur lie le dépôt « (\S+) » à (\S+)$")]
    public void TheAdministratorBindsTheRepository(string repository, string team) =>
        sources.Bind(new TeamBinding(new TeamSpaceId(team), new RepositoryScope(Forge.GitHub, repository)));

    [Given(@"^(\S+) v(\S+) importée dans Microcks le " + Day + " à " + Time + " par l'importeur du dépôt « (\\S+) »$")]
    [Given(@"^(\S+) v(\S+) importée dans Microcks le " + Day + " à " + Time + " par l'importeur du dépôt « (\\S+) », lié à aucune équipe$")]
    public void AnApiImportedByTheImporterOf(string name, string version, string day, string time, string repository) =>
        sources.Import(
            new ImportedApi(ApiIdentity.Of(name, version), [Repository(repository)], []) { ImportedAt = At(day, time) },
            ReferenceText($"{name}-{version}.yaml"));

    [Given(@"^la PR n°(\d+) ouverte sur le dépôt « (\S+) », de tête « (\w+) », modifie le fichier de contrat « (\S+) » pour proposer (\S+ v\S+, qui .+)$")]
    public void APullRequestProposesADescribedVersion(int number, string repository, string head, string path, string proposal) =>
        sources.Open(Repository(repository), number, head, path, ReferenceText(Proposals[proposal]));

    [Given(@"^la PR n°(\d+) est fusionnée le " + Day + " à " + Time + "$")]
    public void APullRequestIsMerged(int number, string day, string time) =>
        sources.End(number, new PullRequestOutcome(PullRequestState.Merged, At(day, time)));

    [Given("^une passe du catalogue faite le " + Day + " à " + Time + "$")]
    public async Task APassOfTheCatalogue(string day, string time)
    {
        clock.Now = At(day, time);
        var token = TestContext.Current.CancellationToken;
        await project.HandleAsync(new ProjectCatalogueCommand(PassId.New()), token);
        await projectOperations.HandleAsync(new ProjectApiOperationsCommand(PassId.New()), token);
    }

    [When(@"^Karim ouvre la page de (\S+) d'(\S+)$")]
    public async Task KarimOpensThePageOfAnOperation(string operation, string api) => page = await Read(api, operation);

    [When(@"^Karim ouvre la page de (\S+)$")]
    public async Task KarimOpensThePageOfAnApi(string api) => page = await Read(api, null);

    [Then(@"^la fiche de l'API montre le propriétaire « (\S+) » et le contrat « (\S+) » en version « (\S+) »$")]
    public void TheCardShowsTheOwnerAndTheContract(string owner, string repository, string version)
    {
        var read = Page();
        Assert.Equal([new TeamSpaceId(owner)], read.Owner.Teams);
        Assert.Equal((repository, version), (read.Repository, read.Api.Version.Value));
    }

    [Then(@"^la fiche de l'API montre le contrat en version « (\S+) », sans dépôt$")]
    public void TheCardShowsTheContractWithoutRepository(string version) =>
        Assert.Equal(((string?)null, version), (Page().Repository, Page().Api.Version.Value));

    [Then("^la fiche de l'API est datée de la passe du " + Day + " à " + Time + "$")]
    public void TheCardIsDatedByThePass(string day, string time) => Assert.Equal(At(day, time), Page().VerifiedAt);

    [Then(@"^les champs de (\S+) ajoutés par la version en vigueur « (\S+) » sont :$")]
    public void TheFieldsAddedByTheVersionInForceAre(string operation, string version, Table table)
    {
        var asked = Assert.IsType<OperationPageViewModel>(Page().Operation);
        Assert.Equal(operation, asked.Operation);
        var added = Assert.IsType<AddedFieldsViewModel>(asked.Added);
        Assert.Equal(version, added.Version);
        Assert.Equal([.. table.Rows.Select(row => (row["champ"], row["où"]))], [.. added.Fields.Select(field => (field.Name, field.Place))]);
    }

    [Then(@"^aucun champ de (\S+) ne porte de version$")]
    public void NoFieldCarriesAVersion(string operation)
    {
        var asked = Assert.IsType<OperationPageViewModel>(Page().Operation);
        Assert.Equal(operation, asked.Operation);
        Assert.NotEmpty(asked.Fields);
        Assert.Null(asked.Added);
    }

    private Task<ApiOperationViewModel> Read(string api, string? operation) =>
        new ReadApiOperationUseCase(sources, operations, new CatalogueFreshness(new StalenessThreshold(TimeSpan.FromDays(7)), clock), new Uri("https://microcks.acme.internal"), SignedInUser.MemberOf())
            .HandleAsync(new ReadApiOperationQuery(new ApiName(api), operation), TestContext.Current.CancellationToken);

    private ApiOperationViewModel Page() => Assert.IsType<ApiOperationViewModel>(page);

    private static RepositoryName Repository(string named) => new(Forge.GitHub, named);

    private static string ReferenceText(string file) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ApiChanges", "reference", file));

    private static DateTimeOffset At(string day, string time) =>
        DateTimeOffset.ParseExact(day + " " + time, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
}
