using Foundry.UnitTest.ApiAssignments;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Application.Design;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.Design;
using Foundry.UnitTest.NominalExamples;
using Reqnroll;
using Foundry.UnitTest.Authorization;

// Bindings of api-descriptions.feature (EP-001-S18, FR-102, FR-103): the description a contract writes of an API and of an
// operation, kept by a pass of the projection (ProjectCatalogueUseCase, then ProjectApiOperationsUseCase) and read on the
// card of the catalogue (ReadCatalogueUseCase) and on the page of an operation (ReadApiOperationUseCase). Microcks, the
// bindings of the instance and the stores are the in-memory doubles of CatalogueSources: Microcks holds the text each
// scenario writes. The clocks are fixed; the dates are read in UTC.
namespace Foundry.UnitTest.Catalogue;

[Binding]
[Scope(Tag = "api-descriptions")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class ApiDescriptionsSteps
{
    private readonly CatalogueSources sources = new();
    private readonly InstanceClock clock = new();
    private readonly ProjectCatalogueUseCase project;
    private readonly ProjectApiOperationsUseCase projectOperations;
    private string? current;
    private CatalogueViewModel? catalogue;
    private ApiOperationViewModel? page;

    public ApiDescriptionsSteps()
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
            sources, new PublishedContractTexts(new ImportedContractTextsOfDesign(sources), new ContractOperationsDescriptions(new YamlContractDescriptions()), NoEventOperations.Instance), sources, sources, NoExampleRequests.Instance);
    }

    [Given(@"^le contrat d'(\S+) (\S+), de (\S+), qui décrit l'API « (.+) »$")]
    public void TheContractDescribesTheApi(string name, string version, string team, string description) =>
        Import(name, version, team, "  description: " + Quoted(description), "{}");

    [Given(@"^le contrat d'(\S+) (\S+), de (\S+), qui ne décrit pas l'API$")]
    public void TheContractDoesNotDescribeTheApi(string name, string version, string team) =>
        Import(name, version, team, string.Empty, "{}");

    [Given(@"^le contrat d'(\S+) (\S+), de (\S+), dont (\S+) dit « (.+) »$")]
    public void TheContractDescribesTheOperation(string name, string version, string team, string operation, string description) =>
        Import(name, version, team, string.Empty, Operation(operation, "description: " + Quoted(description)));

    [Given(@"^le contrat d'(\S+) (\S+), de (\S+), dont (\S+) n'a que le résumé « (.+) »$")]
    public void TheContractSummarisesTheOperation(string name, string version, string team, string operation, string summary) =>
        Import(name, version, team, string.Empty, Operation(operation, "summary: " + Quoted(summary)));

    [Given(@"^le contrat d'(\S+) (\S+), de (\S+), dont (\S+) ne dit rien$")]
    public void TheContractSaysNothingOfTheOperation(string name, string version, string team, string operation) =>
        Import(name, version, team, string.Empty, Operation(operation, "responses: {}"));

    [Given("^une passe du catalogue le " + @"(\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2})$")]
    public async Task APassOfTheCatalogue(string day, string time)
    {
        clock.Now = DateTimeOffset.ParseExact(day + " " + time, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
        await project.HandleAsync(new ProjectCatalogueCommand(PassId.New()), TestContext.Current.CancellationToken);
        await projectOperations.HandleAsync(new ProjectApiOperationsCommand(PassId.New()), TestContext.Current.CancellationToken);
    }

    [When("^Karim ouvre le catalogue$")]
    public async Task KarimOpensTheCatalogue() =>
        catalogue = await new ReadCatalogueUseCase(sources, sources, new StalenessThreshold(TimeSpan.FromDays(7)), clock, SignedInUser.MemberOf())
            .HandleAsync(new ReadCatalogueQuery(CatalogueScopeChoice.All, null), TestContext.Current.CancellationToken);

    [When(@"^Karim ouvre la page de (\S+)$")]
    public async Task KarimOpensThePageOf(string operation) =>
        page = await new ReadApiOperationUseCase(sources, sources, new CatalogueFreshness(new StalenessThreshold(TimeSpan.FromDays(7)), clock), new Uri("https://microcks.acme.internal"), SignedInUser.MemberOf())
            .HandleAsync(new ReadApiOperationQuery(new ApiName(current!), operation), TestContext.Current.CancellationToken);

    [Then(@"^la carte d'(\S+) montre « (.+) »(?: sans la modifier)?$")]
    public void TheCardShows(string name, string description) => Assert.Equal(description, Card(name).Description);

    [Then(@"^la carte d'(\S+) ne montre aucune description$")]
    public void TheCardShowsNoDescription(string name) => Assert.Null(Card(name).Description);

    [Then(@"^la page de l'opération montre « (.+) »$")]
    public void ThePageShows(string description) => Assert.Equal(description, page!.Operation!.Description);

    [Then("^la page de l'opération ne montre aucune description$")]
    public void ThePageShowsNoDescription() => Assert.Null(page!.Operation!.Description);

    private CatalogueApiViewModel Card(string name) => Assert.Single(catalogue!.Apis, api => api.Api.Name.Value == name);

    private void Import(string name, string version, string team, string info, string paths)
    {
        var api = ApiIdentity.Of(name, version);
        var repository = new RepositoryName(Forge.GitHub, team + "/" + name);
        sources.Bind(new TeamBinding(new TeamSpaceId(team), new RepositoryScope(Forge.GitHub, team + "/" + name)));
        sources.ImportApi(new ImportedApi(api, [repository], []));
        sources.Hold(api, new ContractDocument(name + "-" + version + ".yaml",
            $"openapi: 3.0.3\ninfo:\n  title: {name}\n  version: {version}\n{info}\npaths: {paths}\n"));
        current = name;
    }

    private static string Operation(string operation, string member) =>
        $"\n  /{operation.Replace('.', '/')}:\n    get:\n      operationId: {operation}\n      {member}";

    /// <summary>A text as a YAML single-quoted scalar, written as the contract's author wrote it.</summary>
    private static string Quoted(string text) => "'" + text.Replace("'", "''", StringComparison.Ordinal) + "'";
}
