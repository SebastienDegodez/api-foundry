using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design;
using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Design;
// Bindings of catalogue-audit-summary.feature: the dated summary of the last audit on each card of the catalogue, at the
// use-case level (EP-001-S03, FR-102, NFR-02, NFR-03). A pass of the projection (ProjectCatalogueUseCase) audits the
// contract of each API it sees change (ImportedContractAudits, Contract governance) with the ruleset of its owner and
// keeps the summary only; a person reads it (ReadCatalogueUseCase). By the test placement rules of the repository
// (AGENTS.md: Foundry.UnitTest runs no container), Microcks, the bindings of the instance, the audit rules of the teams and
// the store of the catalogue are the in-memory doubles of CatalogueSources: Microcks holds, for each API imported, the text
// of its contract from tests/Resources/reference/api-catalogue. The real Microcks is read by the walking skeleton and the
// adapter tests of Foundry.IntegrationTest. The clocks of the passes and of the reading are fixed; the dates are read in UTC.
using Foundry.UnitTest.NominalExamples;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Foundry.Application.Catalogue;
using Foundry.Application.Shared.Contract;
using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.ContractCompatibility;
using Reqnroll;

namespace Foundry.UnitTest.Catalogue;

[Binding]
[Scope(Tag = "catalogue-audit-summary")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class CatalogueAuditSummarySteps
{
    private const string Day = @"(\d{4}-\d{2}-\d{2})";
    private const string Time = @"(\d{2}:\d{2})";

    /// <summary>The contracts each Given describes, among the contracts of tests/Resources/reference/api-catalogue.</summary>
    private const string Audited = "acme-payments-2.3.0-audited.yaml";
    private const string Changed = "acme-payments-2.3.0-changed.yaml";
    private const string Unreadable = "acme-payments-2.3.0-unreadable.yaml";

    private static readonly string Contracts = Path.Combine(AppContext.BaseDirectory, "Catalogue", "reference", "api-catalogue");

    /// <summary>The contract whose audit with the ruleset of its team counts these errors and warnings.</summary>
    private static readonly Dictionary<(string Name, int Errors, int Warnings), string> Counting = new()
    {
        [("acme-payments", 2, 5)] = Audited,
        [("acme-payments", 0, 3)] = Changed,
    };

    /// <summary>The contract whose audit with the common ruleset counts these errors and warnings.</summary>
    private static readonly Dictionary<(string Name, int Errors, int Warnings), string> CountingWithTheCommonRuleset = new()
    {
        [("acme-payments", 2, 1)] = Audited,
    };

    /// <summary>The contract whose audit finds this rule at error on this operation.</summary>
    private static readonly Dictionary<(string Name, string Rule, string Operation), string> Finding = new()
    {
        [("acme-payments", "audit.error-responses", "refunds.create")] = Audited,
    };

    private readonly CatalogueSources sources = new();
    private readonly InstanceClock passClock = new();
    private readonly InstanceClock readClock = new();
    private readonly ProjectCatalogueUseCase project;
    private readonly ReadCatalogueUseCase read;
    private readonly Dictionary<string, ApiIdentity> imported = [];
    private readonly List<string> privateStrings = [];
    private readonly List<string> auditDetail = [];
    private DateTimeOffset? lastPass;
    private CatalogueViewModel? opened;
    private string? consulted;

    public CatalogueAuditSummarySteps()
    {
        var audits = new ImportedContractAudits(
            new DesignImportedContractTexts(new ImportedContractTextsOfDesign(sources)), new YamlContractOutlines(),
                new TeamAuditRuleChoices(new TeamSpaceAuditRules(sources)));
        var shapes = new YamlContractShapes();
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
            passClock,
            NoProposedApis.Instance);
        read = new ReadCatalogueUseCase(sources, new StalenessThreshold(TimeSpan.FromDays(7)), readClock);
    }

    /// <summary>The ruleset of payments-team: the common rules, the security rules on, one rule at error, one off.</summary>
    [Given(@"^le jeu de règles de (\S+) ajoute les règles de sécurité au jeu de règles commun, garde la règle « ([^»]+) » en erreur et désactive la règle « ([^»]+) »$")]
    public void TheRulesetOfTheTeam(string team, string rule, string disabled) =>
        sources.Rules(new TeamSpaceId(team), new AuditRuleChoices(1, ["security"], Levels((rule, "error"), (disabled, "disabled"))));

    /// <summary>The ruleset of claims-team: the common rules, one rule turned down to a warning.</summary>
    [Given(@"^le jeu de règles de (\S+) met la règle « ([^»]+) » en avertissement$")]
    public void TheRulesetOfTheTeamWarnsOn(string team, string rule) =>
        sources.Rules(new TeamSpaceId(team), new AuditRuleChoices(1, [], Levels((rule, "warning"))));

    [Given(@"^(\S+) v(\S+), de (\S+), importée dans Microcks$")]
    public void AnApiOfATeamImported(string name, string version, string team) => ImportOfTeam(name, version, team, $"{name}-{version}.yaml");

    [Given(@"^(\S+) v(\S+), de (\S+), importée dans Microcks avec un contrat illisible$")]
    public void AnApiOfATeamImportedWithAnUnreadableContract(string name, string version, string team) => ImportOfTeam(name, version, team, Unreadable);

    /// <summary>
    /// The importer of the repository bound to the team failed its last import: it no longer names the API, so the API
    /// ownership rule gives the API an unknown owner, never a common one.
    /// </summary>
    [Given(@"^(\S+) v(\S+), de propriétaire inconnu, importée dans Microcks par l'importeur d'un dépôt de (\S+) dont le dernier import a échoué$")]
    public void AnApiOfAnUnknownOwnerImported(string name, string version, string team)
    {
        var api = ApiIdentity.Of(name, version);
        var repository = Bind(team, name);
        sources.ImportApi(new ImportedApi(api, [], [], [repository]));
        Hold(api, $"{name}-{version}.yaml");
    }

    /// <summary>
    /// The importer reads one repository the administrator bound to both teams with the same precision (the repository
    /// itself): the API ownership rule gives the API both teams.
    /// </summary>
    [Given(@"^(\S+) v(\S+), de (\S+) et de (\S+), importée dans Microcks par l'importeur d'un dépôt lié aux deux équipes avec la même précision$")]
    public void AnApiOfTwoTeamsImported(string name, string version, string team, string otherTeam)
    {
        var api = ApiIdentity.Of(name, version);
        foreach (var owner in (string[])[team, otherTeam])
        {
            sources.Bind(new TeamBinding(new TeamSpaceId(owner), new RepositoryScope(Forge.GitHub, "acme/" + name)));
        }

        sources.ImportApi(new ImportedApi(api, [new RepositoryName(Forge.GitHub, "acme/" + name)], []));
        Hold(api, $"{name}-{version}.yaml");
    }

    [Given(@"^(\S+) v(\S+), de (\S+), et (\S+) v(\S+), API commune, importées dans Microcks$")]
    public void AnApiOfATeamAndACommonApiImported(string name, string version, string team, string commonName, string commonVersion)
    {
        ImportOfTeam(name, version, team, $"{name}-{version}.yaml");
        ImportCommon(commonName, commonVersion);
    }

    [Given(@"^(\S+) v(\S+), de (\S+), (\S+) v(\S+), de (\S+), et (\S+) v(\S+), API commune, importées dans Microcks$")]
    public void TwoApisOfTwoTeamsAndACommonApiImported(
        string name, string version, string team, string otherName, string otherVersion, string otherTeam, string commonName, string commonVersion)
    {
        ImportOfTeam(name, version, team, $"{name}-{version}.yaml");
        ImportOfTeam(otherName, otherVersion, otherTeam, $"{otherName}-{otherVersion}.yaml");
        ImportCommon(commonName, commonVersion);
    }

    [Given(@"^le contrat (?:modifié )?d'(\S+), audité avec le jeu de règles de (\S+), compte (\d+) erreurs? et (\d+) avertissements?$")]
    public void TheContractAuditedWithTheRulesetOfItsTeamCounts(string name, string team, int errors, int warnings) =>
        Hold(Imported(name), Counting[(name, errors, warnings)]);

    [Given(@"^le contrat d'(\S+), audité avec le jeu de règles commun, compte (\d+) erreurs? et (\d+) avertissements?$")]
    public void TheContractAuditedWithTheCommonRulesetCounts(string name, int errors, int warnings) =>
        Hold(Imported(name), CountingWithTheCommonRuleset[(name, errors, warnings)]);

    [Given(@"^le contrat d'(\S+), audité avec le jeu de règles de (\S+), compte (\d+) erreurs? et (\d+) avertissements?, dont la règle « ([^»]+) » en erreur sur (\S+), de correction proposée « ([^»]+) »$")]
    public void TheContractAuditedCountsWithAFinding(string name, string team, int errors, int warnings, string rule, string operation, string correction)
    {
        Hold(Imported(name), Counting[(name, errors, warnings)]);
        auditDetail.AddRange([rule, operation, correction]);
    }

    [Given(@"^le contrat d'(\S+), à l'audit, relève la règle « ([^»]+) » en erreur sur (\S+), de correction proposée « ([^»]+) »$")]
    public void TheContractAuditedFinds(string name, string rule, string operation, string correction)
    {
        Hold(Imported(name), Finding[(name, rule, operation)]);
        auditDetail.AddRange([rule, operation, correction]);
    }

    [Given("^une passe du catalogue le " + Day + " à " + Time + "$")]
    [Given("^une passe du catalogue le " + Day + " à " + Time + @", qui audite \S+ avec le jeu de règles de \S+ et \S+ avec le jeu de règles commun$")]
    [Given("^une passe du catalogue le " + Day + " à " + Time + ", qui audite les trois API$")]
    [Given("^une passe du catalogue le " + Day + " à " + Time + ", sans que personne ne lance « Run audit »$")]
    public async Task APassOfTheCatalogue(string day, string time)
    {
        lastPass = At(day, time);
        passClock.Now = At(day, time);
        await project.HandleAsync(new ProjectCatalogueCommand(), TestContext.Current.CancellationToken);
    }

    [Given(@"^Inès, de \S+, fusionne le " + Day + " à " + Time + @" une modification du contrat d'(\S+), importée dans Microcks$")]
    public void InesMergesAChangeOfTheContract(string day, string time, string name) => Hold(Imported(name), Changed);

    [Given(@"^une modification illisible du contrat d'(\S+), importée dans Microcks$")]
    public void AnUnreadableChangeOfTheContract(string name) => Hold(Imported(name), Unreadable);

    /// <summary>
    /// The private records of the team space. Its audit rule is one the pass reads, as the rules the team chose; its
    /// dictionary, its memory and its journal of decisions are read by no use case of the catalogue: no input of the pass
    /// or of the reading carries them (the host test of the isolation reads them from a real team space).
    /// </summary>
    [Given(@"^l'espace de (\S+) contient le dictionnaire « ([^»]+) », la note de mémoire « ([^»]+) », la règle d'audit « ([^»]+) » en erreur et la raison de rejet « ([^»]+) »$")]
    public void TheTeamSpaceHoldsPrivateData(string team, string dictionary, string memoryNote, string auditRule, string rejectionReason)
    {
        sources.Rules(new TeamSpaceId(team), new AuditRuleChoices(1, [], Levels((auditRule, "error"))));
        privateStrings.AddRange([dictionary, memoryNote, auditRule, rejectionReason]);
    }

    [When(@"^Karim, de (\S+), ouvre le catalogue$")]
    public async Task KarimOpensTheCatalogue(string team)
    {
        opened = (await Read(team, "Toutes", null));
    }

    [When(@"^Karim, de (\S+), ouvre le catalogue le " + Day + " à " + Time + "$")]
    public async Task KarimOpensTheCatalogueAt(string team, string day, string time)
    {
        readClock.Now = At(day, time);
        opened = (await Read(team, "Toutes", null));
    }

    [When(@"^Karim, de (\S+), consulte la carte d'(\S+) au catalogue$")]
    public async Task KarimLooksAtTheCard(string team, string name)
    {
        opened = (await Read(team, "Toutes", null));
        consulted = name;
    }

    [When(@"^(\S+) lit le catalogue sous le filtre « ([^»]+) » et (aucun protocole|le protocole REST)$")]
    public async Task ATeamReadsTheCatalogueUnder(string team, string filter, string protocol)
    {

        opened = (await Read(team, filter, protocol == "aucun protocole" ? null : ApiProtocol.Rest));
    }

    [Then(@"^la carte (?:d'|de )(\S+) montre « (\d+) erreurs?, (\d+) avertissements? »$")]
    public void TheCardShowsTheCounts(string name, int errors, int warnings) =>
        Assert.Equal<(int?, int?)>((errors, warnings), (Audit(name)?.Errors, Audit(name)?.Warnings));

    [Then(@"^le résumé d'(\S+) porte la date du " + Day + " à " + Time + "$")]
    public void TheSummaryIsDated(string name, string day, string time) => Assert.Equal(At(day, time), Audit(name)?.AuditedAt);

    [Then(@"^la carte (?:d'|de )(\S+) montre « (\d+) erreurs?, (\d+) avertissements? », audité le " + Day + " à " + Time + "$")]
    public void TheCardShowsTheDatedCounts(string name, int errors, int warnings, string day, string time) =>
        Assert.Equal<(int?, int?, DateTimeOffset?)>((errors, warnings, At(day, time)), (Audit(name)?.Errors, Audit(name)?.Warnings, Audit(name)?.AuditedAt));

    /// <summary>The card of an API of two teams, as the Given made it: both teams own it, then its summary and its date.</summary>
    [Then(@"^la carte d'(\S+), de (\S+) et de (\S+), montre « (\d+) erreurs?, (\d+) avertissements? », audité le " + Day + " à " + Time + "$")]
    public void TheCardOfTwoTeamsShowsTheDatedCounts(string name, string team, string otherTeam, int errors, int warnings, string day, string time)
    {
        string[] owners = [team, otherTeam];
        Assert.Equal(owners.Order(StringComparer.Ordinal), Card(name).Owner.Teams.Select(owner => owner.Value).Order(StringComparer.Ordinal));
        TheCardShowsTheDatedCounts(name, errors, warnings, day, time);
    }

    [Then(@"^la carte de (\S+) garde son résumé audité le " + Day + " à " + Time + "$")]
    public void TheCardKeepsItsSummary(string name, string day, string time) => Assert.Equal(At(day, time), Audit(name)?.AuditedAt);

    /// <summary>The card of an API of an unknown owner, as the Given made it: never audited, so neither counts nor dates.</summary>
    [Then(@"^la carte de (\S+) montre « pas encore audité », sans nombre d'erreurs ni d'avertissements$")]
    public void TheCardShowsNotAuditedYet(string name)
    {
        Assert.True(Card(name).Owner.IsUnknown(), name + " is listed with an unknown owner, as the Given made it");
        Assert.Equal(new CatalogueAuditViewModel(null, null, null, null), Audit(name));
    }

    [Then(@"^la carte d'(\S+) montre « dernier audit en échec le " + Day + " à " + Time + " »$")]
    public void TheCardShowsTheLastFailure(string name, string day, string time) => Assert.Equal(At(day, time), Audit(name)?.FailedAt);

    [Then(@"^la carte d'(\S+) montre « audit en échec le " + Day + " à " + Time + " », sans nombre d'erreurs ni d'avertissements$")]
    public void TheCardShowsTheFailureOnly(string name, string day, string time) =>
        Assert.Equal(new CatalogueAuditViewModel(null, null, null, At(day, time)), Audit(name));

    [Then(@"^il voit « (\d+) erreurs?, (\d+) avertissements? », audité le " + Day + " à " + Time + "$")]
    public void KarimSeesTheDatedCounts(int errors, int warnings, string day, string time) =>
        TheCardShowsTheDatedCounts(Consulted(), errors, warnings, day, time);

    /// <summary>
    /// The audit on the card holds the two numbers and the dates only, no field of a detail; and no text of the card
    /// carries the rule, the operation or the correction.
    /// </summary>
    [Then(@"^il ne voit ni la règle « ([^»]+) », ni l'opération (\S+), ni la correction proposée « ([^»]+) »$")]
    public void KarimSeesNoDetail(string rule, string operation, string correction)
    {
        var card = JsonSerializer.SerializeToNode(Card(Consulted()));
        Assert.Equal(
            ["AuditedAt", "Errors", "FailedAt", "Warnings"],
            (card?["Audit"] as JsonObject)?.Select(field => field.Key).Order(StringComparer.Ordinal).ToList() ?? []);
        var texts = Texts(card);
        Assert.All([rule, operation, correction], detail => Assert.DoesNotContain(texts, text => text.Contains(detail, StringComparison.Ordinal)));
    }

    /// <summary>
    /// The whole answer of the catalogue, every text it carries. An absence proves something only on an answer that lists
    /// cards carrying the summary of their audit: each card listed must carry the one of the pass.
    /// </summary>
    [Then(@"^aucune de ces quatre chaînes n'apparaît dans ce que le catalogue renvoie à (\S+)$")]
    public void NoPrivateStringReachesTheTeam(string team)
    {
        Assert.NotEmpty(Opened().Apis);
        Assert.All(Opened().Apis, api => Assert.Equal(lastPass, api.Audit?.AuditedAt));
        var answer = Texts(JsonSerializer.SerializeToNode(Opened()));
        Assert.Equal(4, privateStrings.Count);
        Assert.All(privateStrings, text => Assert.DoesNotContain(answer, found => found.Contains(text, StringComparison.Ordinal)));
    }

    [Then(@"^le détail de l'audit d'(\S+) n'y apparaît pas non plus$")]
    public void NoAuditDetailReachesTheTeam(string name)
    {
        var answer = Texts(JsonSerializer.SerializeToNode(Opened()));
        Assert.Equal(3, auditDetail.Count);
        Assert.All(auditDetail, detail => Assert.DoesNotContain(answer, found => found.Contains(detail, StringComparison.Ordinal)));
    }

    /// <summary>Imports an API whose importer reads a repository bound to its team, with this contract.</summary>
    private void ImportOfTeam(string name, string version, string team, string contract)
    {
        var api = ApiIdentity.Of(name, version);
        sources.ImportApi(new ImportedApi(api, [Bind(team, name)], []));
        Hold(api, contract);
    }

    /// <summary>Imports an API whose importer reads no bound repository: a common API.</summary>
    private void ImportCommon(string name, string version)
    {
        var api = ApiIdentity.Of(name, version);
        sources.ImportApi(new ImportedApi(api, [new RepositoryName(Forge.GitHub, "acme/" + name)], []));
        Hold(api, $"{name}-{version}.yaml");
    }

    private RepositoryName Bind(string team, string name)
    {
        sources.Bind(new TeamBinding(new TeamSpaceId(team), new RepositoryScope(Forge.GitHub, team + "/" + name)));
        return new RepositoryName(Forge.GitHub, team + "/" + name);
    }

    private void Hold(ApiIdentity api, string contract)
    {
        imported[api.Name.Value] = api;
        sources.Hold(api, new ContractDocument(contract, File.ReadAllText(Path.Combine(Contracts, contract))));
    }

    private ApiIdentity Imported(string name) =>
        imported.TryGetValue(name, out var api) ? api : throw new InvalidOperationException(name + " was not imported into Microcks");

    private static Dictionary<string, string> Levels(params (string Rule, string Level)[] levels) =>
        levels.ToDictionary(level => level.Rule, level => level.Level, StringComparer.Ordinal);

    private async Task<CatalogueViewModel> Read(string team, string filter, ApiProtocol? protocol) =>
        await read.HandleAsync(new ReadCatalogueQuery(new CatalogueFilter(Scope(filter, team), protocol)), TestContext.Current.CancellationToken);

    private static CatalogueScope Scope(string filter, string team) => filter switch
    {
        "Toutes" => CatalogueScope.All,
        "Mes API" => CatalogueScope.Mine([new TeamSpaceId(team)]),
        "Communes" => CatalogueScope.Common,
        _ => throw new ArgumentException("no such filter of the catalogue: " + filter, nameof(filter)),
    };

    private CatalogueViewModel Opened() => opened ?? throw new InvalidOperationException("the catalogue has not been opened");

    private string Consulted() => consulted ?? throw new InvalidOperationException("no card has been consulted");

    private CatalogueApiViewModel Card(string name) => Assert.Single(Opened().Apis, api => api.Api.Name.Value == name);

    private CatalogueAuditViewModel? Audit(string name) => Card(name).Audit;

    private static DateTimeOffset At(string day, string time) =>
        DateTimeOffset.ParseExact(day + " " + time, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    /// <summary>Every text of a JSON answer, its names and its values, unescaped.</summary>
    private static List<string> Texts(JsonNode? node) => node switch
    {
        JsonObject fields => [.. fields.SelectMany(field => (List<string>)[field.Key, .. Texts(field.Value)])],
        JsonArray items => [.. items.SelectMany(Texts)],
        JsonValue value => [value.ToString()],
        _ => [],
    };
}
