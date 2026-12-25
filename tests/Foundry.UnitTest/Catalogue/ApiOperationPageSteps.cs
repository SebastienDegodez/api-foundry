using Foundry.UnitTest.ApiAssignments;
using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.TeamSpace;
// Bindings of api-operation-page.feature: the page of an operation of the portal, at the use-case level (EP-001-S04,
// FR-103, FR-105, NFR-03). A pass of the projection (ProjectCatalogueUseCase, then ProjectApiOperationsUseCase) lists each
// API and keeps the operations its contract describes (ContractOperationsDescriptions, Contract governance); Karim reads
// the page of an operation (ReadApiOperationUseCase). By the test placement rules of the repository (AGENTS.md:
// Foundry.UnitTest runs no container), Microcks, the bindings of the instance and the stores of the catalogue are the
// in-memory doubles of CatalogueSources: Microcks holds, for each API imported, the text of its contract from
// tests/Resources/reference/api-operations. The real Microcks is read by the walking skeleton of Foundry.IntegrationTest.
// The clocks of the passes and of the reading are fixed; the dates are read in UTC. The page writes each type in French
// from the facts Foundry gives (webui, Q3): the types the steps name in French are those facts, as FrenchTypes lists them.
using Foundry.UnitTest.NominalExamples;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Foundry.Application.Catalogue;
using Foundry.Application.Design;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Messages;
using Foundry.UnitTest.Authorization;
using Reqnroll;

namespace Foundry.UnitTest.Catalogue;

[Binding]
[Scope(Tag = "api-operation-page")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class ApiOperationPageSteps
{
    private const string Day = @"(\d{4}-\d{2}-\d{2})";
    private const string Time = @"(\d{2}:\d{2})";

    private static readonly string Contracts = Path.Combine(AppContext.BaseDirectory, "Catalogue", "reference", "api-operations");

    /// <summary>The type facts Foundry gives for each type the page writes in French (Q3: kind, items, format, unit).</summary>
    private static readonly Dictionary<string, CatalogueFieldType> FrenchTypes = new()
    {
        ["chaîne"] = new("string", null, null, null),
        ["entier en centimes"] = new("integer", null, null, "centimes"),
        ["nombre"] = new("number", null, null, null),
        ["booléen"] = new("boolean", null, null, null),
        ["tableau de chaînes"] = new("array", "string", null, null),
        ["objet"] = new("object", null, null, null),
        ["chaîne, date"] = new("string", null, "date", null),
    };

    /// <summary>The types as the contract of the scenario declares them, in the words of the Examples.</summary>
    private static readonly Dictionary<string, CatalogueFieldType> ContractTypes = new()
    {
        ["number"] = new("number", null, null, null),
        ["boolean"] = new("boolean", null, null, null),
        ["array de string"] = new("array", "string", null, null),
        ["object"] = new("object", null, null, null),
        ["string, format date"] = new("string", null, "date", null),
        ["integer, unité centimes"] = new("integer", null, null, "centimes"),
    };

    /// <summary>The kinds of type the page has a French label for: never the raw label of the contract (Q3).</summary>
    private static readonly HashSet<string> KindsWrittenInFrench = ["string", "integer", "number", "boolean", "array", "object"];

    /// <summary>The fields a field of the page carries, and no other: no count, no value of the traffic, no example.</summary>
    private static readonly string[] FieldFacts = ["Name", "Place", "Required", "Rules", "Type"];

    private readonly CatalogueSources sources = new();
    private readonly InstanceClock passClock = new();
    private readonly InstanceClock readClock = new();
    private readonly ProjectCatalogueUseCase project;
    private readonly ProjectApiOperationsUseCase projectOperations;
    private StalenessThreshold threshold = new(TimeSpan.FromDays(7));
    private Uri mocks = new("https://microcks.acme.internal");
    private string? current;
    private ApiOperationViewModel? page;
    private Exception? refusal;

    public ApiOperationPageSteps()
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
            passClock,
            NoProposedApis.Instance);
        projectOperations = new ProjectApiOperationsUseCase(
            sources, new PublishedContractTexts(new ImportedContractTextsOfDesign(sources), new ContractOperationsDescriptions(new YamlContractDescriptions()), NoEventOperations.Instance), sources, sources, NoExampleRequests.Instance);
    }

    [Given(@"^le contrat d'(\S+) (\S+), de (\S+), dont \S+ porte .+$")]
    [Given(@"^le contrat d'(\S+) (\S+), de (\S+), la version en vigueur, qui ne porte aucune opération \S+$")]
    public void TheContractOfAnApiOfATeam(string name, string version, string team) => ImportOfTeam(name, version, team);

    [Given(@"^le contrat d'(\S+) (\S+), de (\S+), dont le mock est à l'adresse « (\S+) »$")]
    public void TheContractOfAnApiOfATeamMockedAt(string name, string version, string team, string address)
    {
        ImportOfTeam(name, version, team);
        mocks = MicrocksOf(address, name, version);
    }

    /// <summary>
    /// The importer of a repository bound to a team failed its last import: it no longer names the API, so the API ownership
    /// rule gives the API an unknown owner, never a common one.
    /// </summary>
    [Given(@"^le contrat de (\S+) (\S+), sans équipe connue, dont le mock est à l'adresse « (\S+) »$")]
    public void TheContractOfAnApiOfNoKnownTeamMockedAt(string name, string version, string address)
    {
        var api = ApiIdentity.Of(name, version);
        var repository = Bind("ledger-team", name);
        sources.ImportApi(new ImportedApi(api, [], [], [repository]));
        Hold(api);
        mocks = MicrocksOf(address, name, version);
    }

    [Given("^le seuil d'ancienneté est de (\\d+) jours$")]
    public void TheStalenessThresholdIs(int days) => threshold = new StalenessThreshold(TimeSpan.FromDays(days));

    [Given("^une passe du catalogue le " + Day + " à " + Time + "$")]
    [Given(@"^\S+ vérifiée pour la dernière fois le " + Day + " à " + Time + "$")]
    public async Task APassOfTheCatalogue(string day, string time)
    {
        passClock.Now = At(day, time);
        readClock.Now = At(day, time);
        await Pass();
    }

    /// <summary>
    /// Microcks stopped: the pass of the next day fails and writes nothing, as the projector of the instance logs it, and so
    /// does every later one.
    /// </summary>
    [Given(@"^aucune vérification d'\S+ n'a réussi depuis, Microcks arrêté$")]
    public async Task NoVerificationSucceededSince()
    {
        sources.StopMicrocks();
        passClock.Now += TimeSpan.FromDays(1);
        await TryAPass();
    }

    [When(@"^Karim ouvre la page de (\S+) depuis sa carte du catalogue$")]
    [When(@"^Karim ouvre la page de (\S+)$")]
    public async Task KarimOpensThePageOf(string operation)
    {
        await Open(Current(), operation);
    }

    [When(@"^Karim ouvre la page de (\S+) le " + Day + " à " + Time + @"(?: \(.+\))?$")]
    public async Task KarimOpensThePageAt(string operation, string day, string time)
    {
        readClock.Now = At(day, time);
        await Open(Current(), operation);
    }

    [When(@"^Karim ouvre la page de (\S+) d'(\S+), un lien gardé d'une version précédente$")]
    public async Task KarimOpensThePageOfAnOperationOf(string operation, string name)
    {
        await Open(name, operation);
    }

    [Then("^les champs sont listés avec leur type et leur caractère requis ou facultatif :$")]
    public void TheFieldsAreListed(Table fields)
    {
        Assert.Equal(fields.Rows.Select(row => row["champ"]), Fields().Select(field => field.Name));
        Assert.All(fields.Rows, row =>
        {
            var field = Field(row["champ"]);
            Assert.Equal((FrenchTypes[row["type"]], row["caractère"] == "requis"), (field.Type, field.Required));
        });
    }

    [Then("^chaque type a son libellé en français, jamais le libellé brut du contrat$")]
    public void EachTypeHasItsFrenchLabel()
    {
        Assert.NotEmpty(Fields());
        Assert.All(Fields(), field => Assert.Contains(field.Type.Kind ?? string.Empty, KindsWrittenInFrench));
    }

    [Then(@"^les règles du contrat sont montrées : (\S+) de ([\d ]+) à ([\d ]+), (\S+) parmi (.+), (\S+) de (\d+) caractères au plus$")]
    public void TheRulesOfTheContractAreShown(string bounded, string minimum, string maximum, string enumerated, string values, string limited, int maxLength)
    {
        Assert.Equal(
            (new CatalogueBound(Digits(minimum), false), new CatalogueBound(Digits(maximum), false)),
            (Field(bounded).Rules.Minimum, Field(bounded).Rules.Maximum));
        Assert.Equal(values.Split(", "), Field(enumerated).Rules.Values);
        Assert.Equal(maxLength, Field(limited).Rules.MaxLength);
    }

    /// <summary>
    /// Each field carries its name, place, type, requirement and rules, and nothing else; and no text of the page carries a
    /// value the contract gives as an example of a call (an identifier, an amount).
    /// </summary>
    [Then("^aucune valeur de trafic de recette n'est montrée, ni identifiant ni montant observé$")]
    public void NoValueOfTheTrafficIsShown()
    {
        var answer = JsonSerializer.SerializeToNode(Page());
        Assert.All(Fields(), field => Assert.Equal(
            FieldFacts,
            JsonSerializer.SerializeToNode(field)!.AsObject().Select(fact => fact.Key).Order(StringComparer.Ordinal)));
        var texts = Texts(answer);
        Assert.All(["pay_31Fz9c", "2500"], value => Assert.DoesNotContain(texts, text => text.Contains(value, StringComparison.Ordinal)));
    }

    [Then(@"^la fiche de l'API montre « (\S+) » et « version (\S+) »$")]
    public void TheCardShowsTheTeamAndVersion(string team, string version) =>
        Assert.Equal((team, version), (string.Join(", ", Page().Owner.Teams.Select(owner => owner.Value)), Page().Api.Version.Value));

    [Then(@"^la fiche montre « propriétaire inconnu » et « version (\S+) »$")]
    public void TheCardShowsAnUnknownOwner(string version) =>
        Assert.Equal((true, version), (Page().Owner.IsUnknown(), Page().Api.Version.Value));

    [Then(@"^l'adresse du mock à copier est « (\S+) »$")]
    public void TheMockAddressIs(string address) => Assert.Equal(address, Page().MockAddress);

    [Then(@"^les statuts des réponses que le contrat déclare sont « (.+) »$")]
    public void TheDeclaredResponsesAre(string statuses) => Assert.Equal(statuses.Split(", "), Page().Operation?.Responses);

    [Then("^la page affiche « vérifié le " + Day + " " + Time + " »$")]
    public void ThePageShowsItsVerification(string day, string time) => Assert.Equal(At(day, time), Page().VerifiedAt);

    [Then(@"^la page montre les champs de (\S+), la fiche « (\S+) · version (\S+) » et l'adresse du mock « (\S+) »$")]
    public void ThePageStaysReadable(string operation, string team, string version, string address)
    {
        Assert.Equal(operation, Page().Operation?.Operation);
        Assert.NotEmpty(Fields());
        TheCardShowsTheTeamAndVersion(team, version);
        TheMockAddressIs(address);
    }

    [Then("^la page affiche « vérifié le " + Day + " " + Time + " » (sans|avec) la mention « ancienne »$")]
    public void ThePageShowsItsVerificationAndWhetherItIsStale(string day, string time, string mention) =>
        Assert.Equal((At(day, time), mention == "avec"), (Page().VerifiedAt, Page().Stale));

    [Then(@"^la réponse est « (.+) », avec un lien vers la page d'(\S+)$")]
    public void TheAnswerRefusesWithALinkToThePageOfTheApi(string message, string name)
    {
        var notFound = Assert.IsType<OperationNotFoundException>(refusal);
        Assert.Equal(name, notFound.Api.Value);
        Assert.Equal(message, MessageBundle.For(Language.French).Text("ui.refusal." + OperationNotFoundException.Reason));
    }

    [Then("^aucun champ, type ni règle n'est montré$")]
    public void NoFieldIsShown() => Assert.Null(page);

    [Then(@"^le champ (\S+), de type (.+), montre le type « (.+) »$")]
    public void TheFieldShowsItsType(string name, string declared, string shown) =>
        Assert.Equal((ContractTypes[declared], FrenchTypes[shown]), (Field(name).Type, Field(name).Type));

    private void ImportOfTeam(string name, string version, string team)
    {
        var api = ApiIdentity.Of(name, version);
        sources.ImportApi(new ImportedApi(api, [Bind(team, name)], []));
        Hold(api);
    }

    private RepositoryName Bind(string team, string name)
    {
        sources.Bind(new TeamBinding(new TeamSpaceId(team), new RepositoryScope(Forge.GitHub, team + "/" + name)));
        return new RepositoryName(Forge.GitHub, team + "/" + name);
    }

    private void Hold(ApiIdentity api)
    {
        current = api.Name.Value;
        var contract = $"{api.Name.Value}-{api.Version.Value}.yaml";
        sources.Hold(api, new ContractDocument(contract, File.ReadAllText(Path.Combine(Contracts, contract))));
    }

    /// <summary>The address of Microcks as the browser reaches it, the address of the mock less its <c>/rest/name/version</c>.</summary>
    private static Uri MicrocksOf(string address, string name, string version)
    {
        var path = "/rest/" + name + "/" + version;
        return address.EndsWith(path, StringComparison.Ordinal)
            ? new Uri(address[..^path.Length])
            : throw new ArgumentException("the address of the mock of " + name + " " + version + " ends with " + path, nameof(address));
    }

    private async Task Pass()
    {
        await project.HandleAsync(new ProjectCatalogueCommand(PassId.New()), TestContext.Current.CancellationToken);
        await projectOperations.HandleAsync(new ProjectApiOperationsCommand(PassId.New()), TestContext.Current.CancellationToken);
    }

    /// <summary>A pass as the projector of the instance runs it: a Microcks out of reach fails it, and nothing is written.</summary>
    private async Task TryAPass()
    {
        try
        {
            await Pass();
        }
        catch (CatalogueMicrocksUnavailableException)
        {
            // The pass failed; the projector logs it and the last pass stays.
        }
    }

    private async Task Open(string name, string operation)
    {
        var read = new ReadApiOperationUseCase(sources, sources, new CatalogueFreshness(threshold, readClock), mocks, SignedInUser.MemberOf());
        try
        {
            page = (await read.HandleAsync(new ReadApiOperationQuery(new ApiName(name), operation), TestContext.Current.CancellationToken));
        }
        catch (Exception refused) when (refused is OperationNotFoundException or ApiNotInCatalogueException)
        {
            refusal = refused;
        }
    }

    private string Current() => current ?? throw new InvalidOperationException("no contract was imported into Microcks");

    private ApiOperationViewModel Page() => page ?? throw new InvalidOperationException("no page was answered: " + refusal?.Message);

    private IReadOnlyList<CatalogueField> Fields() => Page().Operation?.Fields ?? [];

    private CatalogueField Field(string name) => Assert.Single(Fields(), field => field.Name == name);

    /// <summary>A number as the contract writes it, from the way the page groups its digits (« 99 999 999 »).</summary>
    private static string Digits(string written) => written.Replace(" ", string.Empty, StringComparison.Ordinal);

    private static DateTimeOffset At(string day, string time) =>
        DateTimeOffset.ParseExact(day + " " + time, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    /// <summary>Every text of a JSON answer, its names and its values, unescaped.</summary>
    private static List<string> Texts(JsonNode? node) => node switch
    {
        JsonObject members => [.. members.SelectMany(member => (List<string>)[member.Key, .. Texts(member.Value)])],
        JsonArray items => [.. items.SelectMany(Texts)],
        JsonValue value => [value.ToJsonString()],
        _ => [],
    };
}
