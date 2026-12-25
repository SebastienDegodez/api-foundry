// Bindings of operation-traffic.feature: the calls of recette traffic of each field of an operation and the operations
// observed of its API, on the page of an operation, at the use-case level (EP-001-S11, FR-103, NFR-02, NFR-03). A pass of
// the projection (ProjectCatalogueUseCase, then ProjectApiOperationsUseCase) describes the operations of each API and reads,
// through the port of the catalogue and the adapter that asks Test design (OperationTrafficOfDesign), the counts every
// replica kept by hour; Karim reads the page of an operation (ReadApiOperationUseCase). By the test placement rules of the
// repository (AGENTS.md: Foundry.UnitTest runs no container), Microcks, the bindings and the stores of the catalogue are the
// in-memory doubles of CatalogueSources, Microcks holding acme-payments and its 14 operations from
// tests/Resources/reference/operation-traffic, and the counts of the replicas the in-memory shared volume of the traffic
// counts (SharedCountsVolume); the file adapters are proven by their own tests and the host test of the walking skeleton.
// Each count is kept as the counting pass of a replica writes it, in the hour before the pass: names and numbers only. The
// clocks of the passes and of the reading are fixed; the dates are read in UTC.
using Foundry.UnitTest.ApiAssignments;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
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
using Foundry.UnitTest.TrafficCounts;
using Foundry.UnitTest.Authorization;
using Reqnroll;

namespace Foundry.UnitTest.Catalogue;

[Binding]
[Scope(Tag = "operation-traffic")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed partial class OperationTrafficSteps
{
    private const string Day = @"(\d{4}-\d{2}-\d{2})";
    private const string Time = @"(\d{2}:\d{2})";
    private const string Team = "payments-team";

    private static readonly string Contracts = Path.Combine(AppContext.BaseDirectory, "Catalogue", "reference", "operation-traffic");

    /// <summary>The words a page that alerts would carry: none of them reaches what the portal sends.</summary>
    private static readonly string[] AlertWords = ["problème", "alert", "alerte", "error", "erreur", "warning"];

    private readonly CatalogueSources sources = new();
    private readonly SharedCountsVolume volume = new();
    private readonly InstanceClock passClock = new();
    private readonly InstanceClock readClock = new();
    private readonly ProjectCatalogueUseCase project;
    private readonly Dictionary<string, (int Calls, Dictionary<string, int> Fields)> counted = new(StringComparer.Ordinal);
    private readonly List<string> observedValues = [];
    private StalenessThreshold threshold = new(TimeSpan.FromDays(7));
    private ApiIdentity? api;
    private ContractDescription? contract;
    private ApiOperationViewModel? page;

    public OperationTrafficSteps()
    {
        var shapes = new YamlContractShapes();
        var audits = new ImportedContractAudits(
            new DesignImportedContractTexts(new ImportedContractTextsOfDesign(sources)), new YamlContractOutlines(),
                new TeamAuditRuleChoices(new TeamSpaceAuditRules(sources)));
        project = new ProjectCatalogueUseCase(
            new DesignServedApiOwnerships(new OwnedApisOfDesign(new OwnedApis(sources, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources)), new InMemoryContractReader(), Assigned.Nothing))),
            new ProposedVersionSourcesReader(
                sources,
                new ContractGovernanceVersions(new ContractIdentities(shapes)),
                new TestDesignImportedContracts(new ImportedContractTextsOfDesign(sources)),
                new ContractGovernanceCompatibility(new ContractCompatibilities(shapes)),
                new ContractGovernanceAudits(audits),
                sources),
            sources,
            passClock,
            NoProposedApis.Instance);
    }

    [Given(@"^le contrat d'(\S+) v(\S+), de (\S+), dont \S+ porte .+$")]
    [Given(@"^le contrat d'(\S+) v(\S+), de (\S+), avec ses \d+ opérations$")]
    public void TheContractOfAnApiOfATeam(string name, string version, string team)
    {
        api = ApiIdentity.Of(name, version);
        sources.Bind(new TeamBinding(new TeamSpaceId(team), new RepositoryScope(Forge.GitHub, team + "/" + name)));
        sources.ImportApi(new ImportedApi(api, [new RepositoryName(Forge.GitHub, team + "/" + name)], []));
        var file = $"{name}-{version}.yaml";
        var text = File.ReadAllText(Path.Combine(Contracts, file));
        sources.Hold(api, new ContractDocument(file, text));
        contract = new ContractOperationsDescriptions(new YamlContractDescriptions()).Operations(text);
    }

    /// <summary>
    /// The calls of the operation and of each field of its request the replica counted: « paymentId et amount sont présents
    /// tous les 1 284 », « reason dans 1 102 »; a field no call carried is not counted, and a value a call carried reaches no
    /// count (the counting keeps names and numbers only).
    /// </summary>
    [Given(@"^([\d ]+) appels de recette de (\S+) comptés dans les 7 derniers jours, dans lesquels (.+)$")]
    public void TheCallsOfTheOperationCounted(string calls, string operation, string fields)
    {
        if (CarriedValue().Match(fields) is { Success: true } carried)
        {
            observedValues.Add(carried.Groups["value"].Value);
        }

        var present = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (Match all in PresentInAll().Matches(fields))
        {
            foreach (var name in all.Groups["names"].Value.Split(" et "))
            {
                present[name] = Number(all.Groups["calls"].Value);
            }
        }

        foreach (Match some in PresentInSome().Matches(fields))
        {
            present[some.Groups["name"].Value] = Number(some.Groups["calls"].Value);
        }

        counted[Key(operation)] = (Number(calls), present);
    }

    [Given(@"^(\d+) appels de recette comptés dans les 7 derniers jours pour chacune de ses opérations, sauf (\S+) et (\S+)$")]
    public void CallsCountedForEachOperationBut(int calls, string first, string second)
    {
        foreach (var operation in Contract().Operations.Where(operation => operation.Name != first && operation.Name != second))
        {
            counted[operation.Key] = (calls, []);
        }
    }

    [Given(@"^aucun appel de recette de (\S+) compté dans les 7 derniers jours$")]
    public void NoCallCounted(string operation) => Assert.DoesNotContain(Key(operation), counted.Keys);

    [Given(@"^le seuil d'ancienneté de l'instance est de (\d+) jours$")]
    public void TheStalenessThresholdIs(int days) => threshold = new StalenessThreshold(TimeSpan.FromDays(days));

    /// <summary>The replica kept its counts in the hour before the pass, which reads them and dates them of itself.</summary>
    [Given("^les comptes établis par la passe du catalogue le " + Day + " à " + Time + "$")]
    public async Task TheCountsEstablishedByThePass(string day, string time)
    {
        passClock.Now = At(day, time);
        readClock.Now = passClock.Now;
        KeepCounts(passClock.Now - TimeSpan.FromHours(1));
        await Pass();
    }

    /// <summary>Microcks stopped: the pass of each following day fails and writes nothing, as the projector of the instance logs it.</summary>
    [Given("^les passes suivantes du catalogue ont échoué, Microcks arrêté$")]
    public async Task TheFollowingPassesFailed()
    {
        sources.StopMicrocks();
        for (var days = 0; days < 7; days++)
        {
            passClock.Now += TimeSpan.FromDays(1);
            await TryAPass();
        }
    }

    [When(@"^Karim ouvre la page de (\S+) le " + Day + " à " + Time + @"(?: \(.+\))?$")]
    public async Task KarimOpensThePageAt(string operation, string day, string time)
    {
        readClock.Now = At(day, time);
        page = await new ReadApiOperationUseCase(sources, sources, new CatalogueFreshness(threshold, readClock), new Uri("https://microcks.acme.internal"), SignedInUser.MemberOf())
            .HandleAsync(new ReadApiOperationQuery(Api().Name, operation), TestContext.Current.CancellationToken);
    }

    /// <summary>« 1 102 sur 1 284 appels »: the calls of the field, out of the calls of the operation.</summary>
    [Then(@"^la colonne « Vu dans le trafic » affiche :$")]
    public void TheColumnShows(Table fields)
    {
        foreach (var row in fields.Rows)
        {
            TheColumnShowsFor(row["vu dans le trafic"], row["champ"]);
        }
    }

    [Then(@"^la colonne « Vu dans le trafic » affiche « (.+) » pour (\S+)$")]
    public void TheColumnShowsFor(string shown, string field)
    {
        var written = Shown().Match(shown);
        Assert.True(written.Success, "a count of the column: " + shown);
        var traffic = OperationTraffic();
        Assert.Equal((true, Number(written.Groups["total"].Value)), (traffic.Observed, traffic.Calls));
        Assert.Equal(Number(written.Groups["calls"].Value), Assert.Single(traffic.Fields, counted => counted.Name == field).Calls);
    }

    [Then(@"^les comptes sont datés du " + Day + " à " + Time + @" \(« vu il y a (\d+) h »\)$")]
    public void TheCountsAreDated(string day, string time, int hours) =>
        Assert.Equal((At(day, time), TimeSpan.FromHours(hours)), (OperationTraffic().CountedAt, OperationTraffic().Age));

    [Then(@"^la valeur « (\S+) » n'apparaît nulle part dans ce que le portail envoie à Karim pour afficher la page$")]
    public void NoValueReachesKarim(string value)
    {
        Assert.Equal([value], observedValues);
        Assert.NotEmpty(OperationTraffic().Fields);
        Assert.DoesNotContain(Texts(JsonSerializer.SerializeToNode(Page())), text => text.Contains(value, StringComparison.Ordinal));
    }

    [Then(@"^la fiche de l'API affiche « (\d+) opérations observées sur (\d+) », datée du " + Day + " à " + Time + "$")]
    public void TheCardShowsTheOperationsObserved(int observed, int operations, string day, string time)
    {
        var traffic = Page().Traffic ?? throw new InvalidOperationException("the card of the API carries no traffic counted");
        Assert.Equal((observed, operations, At(day, time)), (traffic.Observed, traffic.Operations, traffic.CountedAt));
    }

    [Then(@"^(\S+) et (\S+) apparaissent dans la fiche sans alerte, sans couleur d'erreur et sans libellé « problème »$")]
    public void TheOperationsNotObservedAppearWithoutAlert(string first, string second)
    {
        Assert.NotNull(Page().Traffic);
        Assert.Contains(first, Page().Operations.Select(operation => operation.Operation));
        Assert.Contains(second, Page().Operations.Select(operation => operation.Operation));
        NoAlertIn(Page());
    }

    [Then(@"^la colonne « Vu dans le trafic » affiche la date du " + Day + " à " + Time + " (avec|sans) le signalement « ancienne »$")]
    public void TheColumnShowsTheDateAndWhetherItIsStale(string day, string time, string mention) =>
        Assert.Equal((At(day, time), mention == "avec"), (OperationTraffic().CountedAt, OperationTraffic().Stale));

    /// <summary>The count of the field is two facts, its name and its calls: no severity, no colour, no verdict.</summary>
    [Then(@"^ce compte n'est présenté ni comme une alerte, ni en couleur d'erreur, ni avec le libellé « problème »$")]
    public void ThisCountIsNoAlert()
    {
        Assert.All(OperationTraffic().Fields, field => Assert.Equal(
            ["Calls", "Name"], JsonSerializer.SerializeToNode(field)!.AsObject().Select(fact => fact.Key).Order(StringComparer.Ordinal)));
        NoAlertIn(Page());
    }

    [Then(@"^la page affiche « opération non observée », datée du " + Day + " à " + Time + "$")]
    public void ThePageShowsTheOperationNotObserved(string day, string time) =>
        Assert.Equal((false, 0, At(day, time)), (OperationTraffic().Observed, OperationTraffic().Calls, OperationTraffic().CountedAt));

    [Then(@"^aucun compte par champ n'est affiché, ni alerte, ni couleur d'erreur, ni libellé « problème »$")]
    public void NoCountByFieldNorAlert()
    {
        Assert.Empty(OperationTraffic().Fields);
        NoAlertIn(Page());
    }

    /// <summary>The counts of the replica of payments-team, in that hour: each operation counted and each field present.</summary>
    private void KeepCounts(DateTimeOffset hour)
    {
        if (counted.Count == 0)
        {
            return;
        }

        IEnumerable<KeyValuePair<ICountedTraffic, CallCount>> counts = counted.SelectMany(operation =>
            (IEnumerable<KeyValuePair<ICountedTraffic, CallCount>>)
            [
                KeyValuePair.Create<ICountedTraffic, CallCount>(new CountedOperation(new OperationKey(operation.Key)), new CallCount(operation.Value.Calls)),
                .. operation.Value.Fields.Select(field => KeyValuePair.Create<ICountedTraffic, CallCount>(
                    new CountedField(new OperationKey(operation.Key), new BodyFieldPlace("request", new FieldPath([field.Key]))), new CallCount(field.Value))),
            ]);
        volume.Save(ReplicaTrafficCounts.Recall(new TeamSpaceId(Team), new ReplicaId("replica-0"), new CountedReceptions(
            new CountedPeriod(new CountingSince(hour), hour + TimeSpan.FromMinutes(10)),
            HourlyCounts.Of([KeyValuePair.Create(new ApiHour(Api(), CountedHour.Of(hour)), ApiTrafficCounts.Of(counts))]))));
    }

    private async Task Pass()
    {
        await project.HandleAsync(new ProjectCatalogueCommand(PassId.New()), TestContext.Current.CancellationToken);
        await new ProjectApiOperationsUseCase(
            sources,
            new PublishedContractTexts(new ImportedContractTextsOfDesign(sources), new ContractOperationsDescriptions(new YamlContractDescriptions()), NoEventOperations.Instance),
            sources,
            new TestDesignOperationTraffic(new OperationTrafficOfDesign(volume), threshold), NoExampleRequests.Instance).HandleAsync(new ProjectApiOperationsCommand(PassId.New()), TestContext.Current.CancellationToken);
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

    private static void NoAlertIn(ApiOperationViewModel shown)
    {
        // The dated summary of the audit the page of an API carries (EP-001-S24) counts errors and warnings: a fact of the
        // contract, read apart from the traffic, whose words are no alert.
        var node = JsonSerializer.SerializeToNode(shown)!.AsObject();
        node.Remove(nameof(ApiOperationViewModel.Audit));
        var texts = Texts(node);
        Assert.All(AlertWords, word => Assert.DoesNotContain(texts, text => text.Contains(word, StringComparison.OrdinalIgnoreCase)));
    }

    private string Key(string operation) =>
        Assert.Single(Contract().Operations, described => described.Name == operation).Key;

    private ApiIdentity Api() => api ?? throw new InvalidOperationException("no contract was imported into Microcks");

    private ContractDescription Contract() => contract ?? throw new InvalidOperationException("no contract was imported into Microcks");

    private ApiOperationViewModel Page() => page ?? throw new InvalidOperationException("the page has not been opened");

    private OperationTrafficViewModel OperationTraffic() =>
        Page().Operation?.Traffic ?? throw new InvalidOperationException("the operation carries no traffic counted");

    /// <summary>A number as the page groups its digits (« 1 284 »).</summary>
    private static int Number(string written) => int.Parse(written.Replace(" ", string.Empty, StringComparison.Ordinal), CultureInfo.InvariantCulture);

    private static DateTimeOffset At(string day, string time) =>
        DateTimeOffset.ParseExact(day + " " + time, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    /// <summary>Every name and every text or number a JSON document holds.</summary>
    private static List<string> Texts(JsonNode? node) => node switch
    {
        JsonObject members => [.. members.SelectMany(member => (List<string>)[member.Key, .. Texts(member.Value)])],
        JsonArray items => [.. items.SelectMany(Texts)],
        JsonValue value => [value.ToJsonString().Trim('"')],
        _ => [],
    };

    [GeneratedRegex(@"^(?<calls>\d[\d ]*) sur (?<total>\d[\d ]*) appels$")]
    private static partial Regex Shown();

    [GeneratedRegex(@"(?<names>\w+(?: et \w+)?) (?:sont présents|est présent) tous les (?<calls>\d[\d ]*\d|\d)")]
    private static partial Regex PresentInAll();

    [GeneratedRegex(@"(?<name>\w+) dans (?<calls>\d[\d ]*\d|\d)")]
    private static partial Regex PresentInSome();

    [GeneratedRegex(@"portant la valeur « (?<value>[^»]+) »")]
    private static partial Regex CarriedValue();
}
