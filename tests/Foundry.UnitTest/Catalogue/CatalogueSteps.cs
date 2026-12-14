using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design;
using Foundry.Application.TeamSpace;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Design;
// Bindings of api-catalogue.feature: the catalogue of the portal at the use-case level (EP-001-S01, FR-101, FR-102). A
// pass of the projection (ProjectCatalogueUseCase) reads the APIs of Microcks with their owner, through the real API
// ownership rule (OwnedApis, TeamSpaceRepositoryOwners), and keeps the catalogue; Karim reads it
// (ReadCatalogueUseCase). Microcks, the bindings and the store are the in-memory doubles of CatalogueSources; the clock
// of the pass is fixed. The dates are read in UTC.
using Foundry.UnitTest.NominalExamples;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Foundry.Application.Catalogue;
using Foundry.Application.Shared.Contract;
using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.ContractCompatibility;
using Reqnroll;

namespace Foundry.UnitTest.Catalogue;

[Binding]
[Scope(Tag = "api-catalogue")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class CatalogueSteps
{
    private const string Common = "API commune";
    private const string Unknown = "propriétaire inconnu";

    private readonly CatalogueSources sources = new();
    private readonly ProjectCatalogueUseCase project;
    private readonly ReadCatalogueUseCase read;
    private CatalogueViewModel? opened;

    public CatalogueSteps()
    {
        var shapes = new YamlContractShapes();
        var audits = new ImportedContractAudits(
            new DesignImportedContractTexts(new ImportedContractTextsOfDesign(sources)), new YamlContractOutlines(),
                new TeamAuditRuleChoices(new TeamSpaceAuditRules(sources)));
        project = new ProjectCatalogueUseCase(
            new OwnedApis(sources, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources)), new InMemoryContractReader()),
            new RestApiIndicators(
                new ContractGovernanceAudits(audits),
                new ProposedVersionSourcesReader(
                    sources,
                    new ContractGovernanceVersions(new ContractIdentities(shapes)),
                    new TestDesignImportedContracts(new RetrieveImportedContractUseCase(sources)),
                    new ContractGovernanceCompatibility(new ContractCompatibilities(shapes))),
                sources),
            sources,
            new PassClock(),
            NoProposedApis.Instance);
        read = new ReadCatalogueUseCase(sources, new StalenessThreshold(TimeSpan.FromDays(7)), new PassClock());
    }

    [Given(@"^l'administrateur lie le dépôt « (\S+) » à (\S+) et le dépôt « (\S+) » à (\S+)$")]
    public void TheAdministratorBindsTwoRepositories(string first, string firstTeam, string second, string secondTeam)
    {
        Bind(first, firstTeam);
        Bind(second, secondTeam);
    }

    [Given(@"^(\S+) v(\S+) importée dans Microcks le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2}) par l'importeur du dépôt « (\S+) »$")]
    [Given(@"^(\S+) v(\S+) importée dans Microcks le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2}) par l'importeur du dépôt « (\S+) », lié à aucune équipe$")]
    public void AnApiImportedByTheImporterOf(string name, string version, string day, string time, string repository) =>
        sources.ImportApi(new ImportedApi(ApiIdentity.Of(name, version), [Repository(repository)], []) { ImportedAt = At(day, time) });

    [Given(@"^(\S+) v(\S+) importée dans Microcks le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2}) par l'importeur du dépôt « (\S+) », dont le dernier import a échoué$")]
    public void AnApiImportedByAFailedImporterOf(string name, string version, string day, string time, string repository) =>
        sources.ImportApi(new ImportedApi(ApiIdentity.Of(name, version), [], [], [Repository(repository)]) { ImportedAt = At(day, time) });

    [Given(@"^le service gRPC (\S+) v(\S+) importé dans Microcks le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2})$")]
    public void AGrpcServiceImported(string name, string version, string day, string time) =>
        sources.ImportOtherService(ApiIdentity.Of(name, version), At(day, time));

    [Given(@"^une passe du catalogue faite après (?:cet import|ces imports)$")]
    public Task APassOfTheCatalogue() => project.HandleAsync(new ProjectCatalogueCommand(), TestContext.Current.CancellationToken);

    [When(@"^Karim ouvre le catalogue$")]
    public async Task KarimOpensTheCatalogue()
    {
        opened = (await read.HandleAsync(new ReadCatalogueQuery(new CatalogueFilter(CatalogueScope.All, null)), TestContext.Current.CancellationToken));
    }

    [Then(@"^le catalogue liste ces API :$")]
    public void TheCatalogueListsTheseApis(DataTable expected) =>
        Assert.Equal(
            expected.Rows.Select(row => new List<string> { row["API"], row["propriétaire"], row["version"], row["importée le"] }).ToList(),
            Opened().Apis.Select(api => new List<string> { api.Api.Name.Value, Owner(api.Owner), "v" + api.Api.Version.Value, Imported(api.ImportedAt) }).ToList());

    [Then(@"^la mention « API commune » n'apparaît pas pour (\S+)$")]
    public void TheCommonMentionIsNotShownFor(string name)
    {
        var api = Assert.Single(Opened().Apis, listed => listed.Api.Name.Value == name);
        Assert.NotEqual(Common, Owner(api.Owner));
        Assert.False(api.Owner.IsCommon());
    }

    [Then(@"^le catalogue liste (\S+), (\S+) et (\S+)$")]
    public void TheCatalogueListsTheseNames(string first, string second, string third) =>
        Assert.Equal([first, second, third], Opened().Apis.Select(api => api.Api.Name.Value));

    [Then(@"^le catalogue ne liste pas (\S+)$")]
    public void TheCatalogueDoesNotList(string name) => Assert.DoesNotContain(name, Opened().Apis.Select(api => api.Api.Name.Value));

    private CatalogueViewModel Opened() => opened ?? throw new InvalidOperationException("Karim has not opened the catalogue");

    private void Bind(string repository, string team) =>
        sources.Bind(new TeamBinding(new TeamSpaceId(team), new RepositoryScope(Forge.GitHub, repository)));

    private static RepositoryName Repository(string named) => new(Forge.GitHub, named);

    private static DateTimeOffset At(string day, string time) =>
        DateTimeOffset.ParseExact(day + " " + time, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    private static string Imported(DateTimeOffset? at) =>
        at is { } date ? date.ToUniversalTime().ToString("yyyy-MM-dd 'à' HH:mm", CultureInfo.InvariantCulture) : "date d'import inconnue";

    private static string Owner(ApiOwner owner) =>
        owner.IsUnknown() ? Unknown : owner.IsCommon() ? Common : string.Join(',', owner.Teams.Select(team => team.Value));
}
