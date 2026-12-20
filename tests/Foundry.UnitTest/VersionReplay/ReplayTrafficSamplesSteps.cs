// Bindings of replay-traffic-samples.feature: the traffic samples of the replay of a proposed version at the use-case level
// (EP-003-S04, FR-302, NFR-02). The internal view of the catalogue holds acme-payments v2.4.1 and the 61 verified examples of
// tests/Resources/reference/version-replay/acme-payments-2.4.1-examples.yaml; the opening of the pull request that proposes
// v3.0.0 is the comparison a pass keeps of it, touching refunds.create and payments.capture. Each pass runs
// PrepareVersionReplaysUseCase with the real adapter of the traffic (TestDesignReplayTraffic) over Test design's real
// sampler (TrafficSamplesOfDesign): the exchanges of payments-team in an in-memory log of Traffic observation, the contract of
// acme-payments v2.4.1 (AcmeRefundsContract) read from an in-memory Microcks, the seed of payments-team from an in-memory team
// folder; the calls every replica counted are the counts of Test design's published IDesignOperationTraffic, answered by a
// double that holds the 1 240 calls of refunds.create. Microcks answers the 64 examples of v2.4.1; the forge is the real
// ForgeReplayPullRequests, whose deliveries are recorded instead of being opened. Inès and Karim read the « Changements »
// page (ReadApiChangesUseCase) and its Markdown (WriteChangesContextUseCase, words of the French message file). The dates are
// read in UTC.
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Numerics;
using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Messages;
using Foundry.Domain.Design;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TeamSpace;
using Foundry.UnitTest.TrafficDeduplication;
using Foundry.UnitTest.TrafficReception;
using Foundry.UnitTest.Authorization;
using Reqnroll;
using YamlDotNet.RepresentationModel;

namespace Foundry.UnitTest.VersionReplay;

[Binding]
[Scope(Tag = "replay-traffic-samples")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class ReplayTrafficSamplesSteps
{
    private const string Api = "acme-payments";
    private const string Refunds = "POST /refunds";
    private const string Capture = "POST /payments/{paymentId}/capture";
    private const string Masked = "****";
    private const string Dataset = "acme-payments-2.4.1-examples.yaml";

    // The written form of the IBANs generators.format v1 draws (PRD §9): FR, its key, bank 30006, branch 00001, then the
    // account and its RIB key, by groups of four: « FR76 3000 6000 0112 3456 7890 189 », 27 characters without the spaces.
    private const string WrittenIban = "^FR[0-9]{2} 3000 6000 01[0-9]{2} [0-9]{4} [0-9]{4} [0-9]{3}$";

    // The request headers a sample may write: none of the traffic of test but these (NFR-02).
    private static readonly string[] WrittenHeaders = ["Content-Type", "Accept"];

    // The 3 examples of the dataset reviewed and delivered but not replayed yet in Microcks (the header of the dataset).
    private static readonly string[] NotReplayed = ["remboursement-31", "remboursement-32", "consultation-32"];

    private static readonly TeamSpaceId PaymentsTeam = new("payments-team");
    private static readonly ApiIdentity InForce = ApiIdentity.Of(Api, "2.4.1");

    /// <summary>
    /// The 6 equivalence classes of the 1 240 calls of refunds.create: the reason the call sends (enumerated by the contract)
    /// and the status it was answered; each with its calls, the most called first. Every call sends the iban the sender
    /// masked and the amount 2500.
    /// </summary>
    private static readonly (string Reason, int Status, int Calls)[] Classes =
    [
        ("duplicate", 201, 400),
        ("fraudulent", 201, 300),
        ("requested_by_customer", 201, 250),
        ("duplicate", 422, 180),
        ("fraudulent", 422, 100),
        ("requested_by_customer", 422, 10),
    ];

    private readonly KeptCatalogue store = new();
    private readonly HeldExamples microcks = new();
    private readonly RecordedForge forge = new();
    private readonly SetClock clock = new();
    private readonly InMemoryObservedCalls traffic = new();
    private readonly InMemoryContracts contracts = new();
    private readonly InMemoryContractReader contractReader = new();
    private readonly InMemoryTeamFolder teamFolder = new();
    private readonly CountedCalls counted = new();
    private readonly Dictionary<string, string> sentHeaders = [];
    private int? clearIbanClass;
    private string? clearIban;
    private bool observed;
    private StalenessThreshold threshold = new(TimeSpan.FromDays(7));
    private RepositoryName repository = new(Forge.GitHub, "acme/payments-contracts");
    private List<ReplayableExample> dataset = [];
    private ApiChangesViewModel? page;
    private string markdown = string.Empty;

    public ReplayTrafficSamplesSteps()
    {
        var document = new ContractDocument("acme-payments-2.4.1.yaml", "contrat acme-payments 2.4.1 de Microcks");
        contracts.ImportApi(InForce, document);
        contractReader.Prepare(document.Name, AcmeRefundsContract.Contract());
    }

    [Given(@"^l'administrateur lie le dépôt « (\S+) » à payments-team, qui écrit ses PR en français$")]
    public void TheAdministratorBindsTheRepository(string bound)
    {
        repository = new RepositoryName(Forge.GitHub, bound);
        forge.Language = "fr";
    }

    [Given(@"^acme-payments v2\.4\.1 en vigueur avec les (\d+) exemples vérifiés de refunds\.create et refunds\.get du jeu « (\S+) »$")]
    public void TheVersionInForceWithItsVerifiedExamples(int verified, string file)
    {
        Assert.Equal(Dataset, file);
        dataset = VersionReplaySteps.DatasetExamples(file);
        Assert.Equal(verified, dataset.Count(example => !NotReplayed.Contains(example.Example)));
        microcks.Hold(InForce, dataset);
    }

    [Given(@"^payments-team a la graine (\d+)$")]
    public void PaymentsTeamHasTheSeed(int seed) => teamFolder.Configure(PaymentsTeam, seed.ToString(CultureInfo.InvariantCulture));

    [Given(@"^le seuil d'ancienneté est de (\d+) jours$")]
    public void TheStalenessThreshold(int days) => threshold = new StalenessThreshold(TimeSpan.FromDays(days));

    [Given(@"^du 2026-12-02 au 2026-12-09, 1 240 appels de recette à refunds\.create observés, répartis en (\d+) classes d'équivalence$")]
    public void TheCallsOfRefundsCreateObserved(int classes)
    {
        Assert.Equal(classes, Classes.Length);
        ObserveRefunds();
    }

    [Given(@"^un échantillon de refunds\.create dont l'émetteur a remplacé le champ iban par « (.+) » et dont le champ amount vaut (\d+)$")]
    public void ASampleWithTheIbanMasked(string mask, int amount)
    {
        Assert.Equal(Masked, mask);
        Assert.Equal(2500, amount);
        ObserveRefunds();
    }

    [Given(@"^une autre classe de refunds\.create dont l'émetteur a laissé en clair l'iban « (\S+) »$")]
    public void AnotherClassWithTheIbanInClear(string iban)
    {
        // The third class, among the 5 most called: only the rule on values in clear keeps it out of the file.
        clearIbanClass = 2;
        clearIban = iban;
    }

    [Given(@"^du 2026-12-02 au 2026-12-09, 1 240 appels de recette à refunds\.create envoyés avec l'en-tête Authorization « (.+) » et le cookie « (.+) »$")]
    public void TheCallsSentWithTheirCredentials(string authorization, string cookie)
    {
        sentHeaders["authorization"] = authorization;
        sentHeaders["cookie"] = cookie;
        ObserveRefunds();
    }

    [Given(@"^la v3\.0\.0 touche aussi payments\.capture, sans aucun appel de recette observé du 2026-12-02 au 2026-12-09$")]
    public void CaptureTouchedWithoutTraffic() => ObserveRefunds();

    [Given(@"^la PR de rejeu de la v3\.0\.0 ouverte le (\d{4}-\d{2}-\d{2}) avec (\d+) échantillons de trafic pour refunds\.create, représentant 1 240 appels$")]
    public async Task TheReplayOpenedWithItsSamples(string day, int samples)
    {
        ObserveRefunds();
        await ProposedAsync(At(day, "10:00"), 42);
        Assert.Equal(samples, SamplesOf(Refunds).Count);
    }

    [When(@"^Inès ouvre le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2}) la PR n°(\d+) du dépôt « (\S+) » qui propose acme-payments v3\.0\.0, qui touche refunds\.create et payments\.capture$")]
    public async Task InesOpensThePullRequestThatProposes(string day, string time, int number, string bound)
    {
        Assert.Equal(repository.Value, bound);
        await ProposedAsync(At(day, time), number);
    }

    [Then(@"^la PR de rejeu porte, à côté des (\d+) exemples vérifiés de la v2\.4\.1, (\d+) échantillons de trafic écrits comme exemples de la v3\.0\.0 pour refunds\.create, ceux des 5 classes les plus appelées, trafic-1-400-appels la plus appelée$")]
    public void TheReplayCarriesTheSamplesBesideTheVerifiedExamples(int verified, int samples)
    {
        var file = WrittenFile(out var version);
        Assert.Equal("3.0.0", version);
        Assert.Equal(verified, Names(file).Count(name => dataset.Any(example => ReplayNames.OfExample(example.Example) == name)));
        var written = SamplesOf(Refunds);
        Assert.Equal(samples, written.Count);
        Assert.Equal(
            Classes.Take(samples).Select((found, rank) => (ReplayNames.OfSample(rank + 1, found.Calls), found.Reason, found.Status.ToString(CultureInfo.InvariantCulture))),
            written.Select(sample => (sample.Name, Scalar(Body(sample, "request"), "reason"), Status(sample))).OrderBy(sample => sample.Name, StringComparer.Ordinal));
    }

    [Then(@"^dans la PR, chaque échantillon porte le nom et la version de l'algorithme « (.+) »$")]
    public void EachSampleCitesItsAlgorithm(string algorithm)
    {
        var body = Assert.Single(forge.Deliveries).Description().Body.Value;
        Assert.All(SampleNames(Refunds), name =>
            Assert.Contains(body.Split('\n'), line => line.Contains(name, StringComparison.Ordinal) && line.Contains(algorithm, StringComparison.Ordinal)));
    }

    [Then(@"^dans la PR de rejeu, iban porte un IBAN français de (\d+) caractères dont la clé de contrôle est valide, écrit par groupes de quatre comme « (.+) », qui n'est ni « (.+) » ni aucune valeur d'iban du trafic reçu$")]
    public void TheIbanIsASyntheticFrenchIban(int length, string shown, string mask)
    {
        Assert.Matches(WrittenIban, shown);
        var samples = SamplesOf(Refunds);
        Assert.NotEmpty(samples);
        Assert.All(samples, sample =>
        {
            var written = Scalar(Body(sample, "request"), "iban");
            Assert.Matches(WrittenIban, written);
            var iban = written.Replace(" ", string.Empty, StringComparison.Ordinal);
            Assert.Equal(length, iban.Length);
            Assert.True(IsValidIban(iban), iban + " has no valid key");
            Assert.NotEqual(mask, written);
            Assert.DoesNotContain(iban, ReceivedIbans());
            Assert.DoesNotContain(written, ReceivedIbans());
        });
    }

    [Then(@"^l'iban « (\S+) » n'apparaît nulle part dans le fichier écrit dans git$")]
    public void TheIbanInClearIsNowhereInTheFile(string iban)
    {
        Assert.Equal(clearIban, iban);
        var file = Assert.Single(Assert.Single(forge.Deliveries).Files()).Content;
        Assert.DoesNotContain(iban, file, StringComparison.Ordinal);
        Assert.DoesNotContain(iban[..4] + " " + iban[4..8], file, StringComparison.Ordinal);
        Assert.NotEmpty(SamplesOf(Refunds));
    }

    [Then(@"^aucun échantillon de la PR de rejeu ne porte d'en-tête de requête autre que Content-Type ou Accept$")]
    public void NoSampleWritesAHeaderOfTheTraffic()
    {
        var samples = SamplesOf(Refunds);
        Assert.NotEmpty(samples);
        Assert.All(samples, sample => Assert.All(RequestHeaders(sample), header =>
            Assert.Contains(header, WrittenHeaders, StringComparer.OrdinalIgnoreCase)));
    }

    [Then(@"^ni « (.+) » ni « (.+) » n'apparaît nulle part dans le fichier écrit dans git$")]
    public void NeitherCredentialIsInTheFile(string token, string session)
    {
        var file = Assert.Single(Assert.Single(forge.Deliveries).Files()).Content;
        Assert.Equal("Bearer " + token, sentHeaders["authorization"]);
        Assert.Contains(session, sentHeaders["cookie"], StringComparison.Ordinal);
        Assert.DoesNotContain(token, file, StringComparison.Ordinal);
        Assert.DoesNotContain(session, file, StringComparison.Ordinal);
        Assert.DoesNotContain(token, Assert.Single(forge.Deliveries).Description().Body.Value, StringComparison.Ordinal);
    }

    [Then(@"^amount garde la valeur (\d+)$")]
    public void TheAmountIsKept(int amount) =>
        Assert.All(SamplesOf(Refunds), sample => Assert.Equal(amount.ToString(CultureInfo.InvariantCulture), Scalar(Body(sample, "request"), "amount")));

    [Then(@"^« (.+) » n'apparaît nulle part dans le fichier écrit dans git$")]
    public void TheMaskIsNowhereInTheFile(string mask)
    {
        var file = Assert.Single(Assert.Single(forge.Deliveries).Files());
        Assert.DoesNotContain(mask, file.Content, StringComparison.Ordinal);
    }

    [When(@"^Inès ouvre la page « Changements » d'acme-payments v3\.0\.0$")]
    public async Task InesOpensTheChangesPage() => page = await PageAsync();

    [Then(@"^la ligne de refunds\.create affiche « (.+) »$")]
    public void TheLineOfRefundsCreateShows(string shown) => Assert.Equal(shown, SamplesLine(OperationOf(page!, Refunds)));

    [Then(@"^l'information porte sa date, le (\d{4}-\d{2}-\d{2})$")]
    public void TheInformationIsDated(string day) =>
        Assert.Equal(day, OperationOf(page!, Refunds).Samples?.SampledAt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));

    [Then(@"^la PR de rejeu ne porte pour payments\.capture que ses exemples vérifiés, aucun échantillon de trafic$")]
    public void TheReplayCarriesNoSampleOfCapture()
    {
        Assert.NotEmpty(SamplesOf(Refunds));
        Assert.Empty(SamplesOf(Capture));
        Assert.DoesNotContain(Assert.Single(forge.Deliveries).Files().Single().Content.Split('\n'), line => line.Contains("/capture", StringComparison.Ordinal));
    }

    [Then(@"^la page « Changements » affiche « (.+) » pour payments\.capture$")]
    public async Task ThePageShowsNoTrafficForCapture(string shown) => Assert.Equal(shown, SamplesLine(OperationOf(await PageAsync(), Capture)));

    [When(@"^Karim, de l'équipe checkout, lit la page « Changements » d'acme-payments v3\.0\.0 et son Markdown$")]
    public async Task KarimReadsThePageAndItsMarkdown()
    {
        page = await PageAsync();
        markdown = new WriteChangesContextUseCase(new MessagesOperationContextWording()).Handle(new WriteChangesContextQuery(new ApiName(Api), page, Language.French));
    }

    [Then(@"^il lit les seuls comptes « (.+) »$")]
    public void HeReadsTheCountsOnly(string shown)
    {
        Assert.Equal(shown, SamplesLine(OperationOf(page!, Refunds)));
        Assert.Contains(shown, Normalized(markdown), StringComparison.Ordinal);
    }

    [Then(@"^aucun corps de requête, aucune valeur de champ ni aucun contenu d'échantillon n'apparaît, ni dans la page ni dans le Markdown$")]
    public void NoValueOfASampleAppears()
    {
        var json = JsonSerializer.Serialize(page);
        var values = SamplesOf(Refunds).SelectMany(SampleValues).Distinct(StringComparer.Ordinal).ToList();
        Assert.NotEmpty(values);
        Assert.All(values, value =>
        {
            Assert.DoesNotContain(value, json, StringComparison.Ordinal);
            Assert.DoesNotContain(value, markdown, StringComparison.Ordinal);
        });
        Assert.DoesNotContain(Masked, markdown, StringComparison.Ordinal);
        Assert.DoesNotContain("trafic-", json, StringComparison.Ordinal);
        Assert.DoesNotContain("trafic-", markdown, StringComparison.Ordinal);
    }

    /// <summary>The 1 240 calls of refunds.create are observed: received when the pull request is opened.</summary>
    private void ObserveRefunds() => observed = true;

    /// <summary>
    /// The 1 240 calls of refunds.create, received by payments-team on the service acme-payments with the headers sent, the
    /// iban masked unless the class was given one in clear, and their count by every replica.
    /// </summary>
    private void ReceiveRefunds()
    {
        var call = 0;
        foreach (var (reason, status, calls) in Classes)
        {
            var iban = call == clearIbanClass ? clearIban! : Masked;
            call++;
            var request = "{\"iban\":\"" + iban + "\",\"amount\":2500,\"reason\":\"" + reason + "\"}";
            var response = status == 201 ? "{\"id\":\"rf_8Kq2x" + call + "\",\"status\":\"PENDING\"}" : "{\"code\":\"REFUND_REFUSED_" + call + "\"}";
            traffic.Receive(PaymentsTeam, calls, Api, Refunds, (status, request, response), sentHeaders);
        }

        counted.Count(InForce, Refunds, Classes.Sum(found => found.Calls));
    }

    /// <summary>
    /// The pull request that proposes v3.0.0 opened at this moment: the internal view a pass of the catalogue keeps then, its
    /// comparison of v2.4.1 → v3.0.0 touching refunds.create and payments.capture, and the examples of v2.4.1 with their last
    /// test, then the replay step of that pass.
    /// </summary>
    private async Task ProposedAsync(DateTimeOffset at, int number)
    {
        if (observed)
        {
            ReceiveRefunds();
            observed = false;
        }

        var comparison = new VersionComparison(
            new ComparisonSubject(new ApiName(Api), new ProposingPullRequest(
                new PullRequestKey(repository, new PullRequestNumber(number)),
                new PullRequestHead(new Uri($"https://github.com/{repository.Value}/pull/{number}"), new CommitId("a1b2c3d")))),
            new ComparisonOutcome(
                new ComparisonBasis(new ComparedVersions(new ApiVersion("2.4.1"), new ApiVersion("3.0.0")),
                    new ComparisonPrint(new OperationsPrint("print-2.4.1"), new OperationsPrint("print-3.0.0"))),
                new ComparisonFindings(ComparisonState.ProposedAt(at), ChangedOperations.Of([
                    Touched(Refunds, "refunds.create"),
                    Touched(Capture, "payments.capture"),
                ]))));
        forge.Proposing = new OpenPullRequest(number, comparison.Subject.PullRequest.Head.Address, "a1b2c3d", "main");
        var entry = new CatalogueEntry(new ServedApi(InForce, ApiProtocol.Rest),
                new ApiImport(ApiOwner.Of([PaymentsTeam]), new ImportDate(new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero))))
            .ExaminedAs(ApiExamples.Of(dataset.Select(Delivery)));
        await store.WriteAsync(InternalCatalogue.Of(CatalogueEntries.Of([entry], []), new CataloguePass(at, VersionComparisons.Of([comparison]))),
            TestContext.Current.CancellationToken);
        clock.Now = at;
        var sampler = new TrafficSamplesOfDesign(
            TrafficProposalWiring.Sources(contracts, contractReader, traffic),
            new ObservedTrafficExchanges(new Foundry.Application.Traffic.TrafficObservations(traffic, traffic, traffic)),
            new TeamGenerationSettings(new TeamSpaceSettings(teamFolder, new NoTeamAiChoices())),
            new SeededDrawSource());
        var prepare = new PrepareVersionReplaysUseCase(
            store, microcks, new ForgeReplayPullRequests(forge.OpenAsync, forge.AddressOfAsync, forge.UpdateAsync, forge, forge),
            new TestDesignReplayTraffic(sampler, counted, threshold), clock);
        await prepare.HandleAsync(new PrepareVersionReplaysCommand(PassId.New()), TestContext.Current.CancellationToken);
    }

    private static ChangedOperation Touched(string key, string id) => new(
        new OperationName(new OperationKey(key), new OperationId(id)),
        new OperationChanges([new OperationChange(
            new ChangeSite(new ChangePlace(new MessagePart("request"), ["metadata"]), new ChangeFacet(new ChangeKind("property"), new ChangeValue("metadata"))),
            new ChangeJudgement(new ChangeSign("added"), new ChangeVerdict("compatible")))]));

    private Task<ApiChangesViewModel> PageAsync() =>
        new ReadApiChangesUseCase(store, new Foundry.UnitTest.Catalogue.NoKeptOperations(), new Foundry.UnitTest.MigrationGuides.KeptReviews(), new CatalogueFreshness(threshold, clock), SignedInUser.MemberOf())
            .HandleAsync(new ReadApiChangesQuery(new ApiName(Api)), TestContext.Current.CancellationToken);

    /// <summary>An example of the dataset as the internal view keeps it: reviewed by Inès, merged, replayed with success unless it is one of the 3 not replayed.</summary>
    private static DeliveredApiExample Delivery(ReplayableExample example)
    {
        var delivered = new DateTimeOffset(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);
        return new(
            example.ExampleOf(),
            new ExampleTrace(
                new ExampleMaking(new ExampleAnswer("nominal", example.Response.Status), new ValueList<string>(["dictionary"])),
                new ExampleProof(
                    new ExampleEndorsement(new ExampleReviewer("Inès", delivered), delivered),
                    NotReplayed.Contains(example.Example) ? null : new ExampleReplay(ReplayOutcome.Passed, new DateTimeOffset(2026, 12, 8, 9, 0, 0, TimeSpan.Zero)))));
    }

    /// <summary>The one examples file of the one replay pull request, and the version it names.</summary>
    private YamlMappingNode WrittenFile(out string version)
    {
        var file = Assert.Single(Assert.Single(forge.Deliveries).Files());
        var yaml = new YamlStream();
        yaml.Load(new StringReader(file.Content));
        var root = (YamlMappingNode)yaml.Documents[0].RootNode;
        version = ((YamlScalarNode)((YamlMappingNode)root["metadata"])["version"]).Value!;
        return (YamlMappingNode)root["operations"];
    }

    private static IEnumerable<string> Names(YamlMappingNode operations) =>
        operations.Children.Values.Cast<YamlMappingNode>().SelectMany(operation => operation.Children.Keys.Cast<YamlScalarNode>().Select(name => name.Value!));

    /// <summary>The names of the traffic samples written under that operation: those that are none of the verified examples of the dataset.</summary>
    private List<string> SampleNames(string operation) => [.. SamplesOf(operation).Select(sample => sample.Name)];

    /// <summary>The traffic samples written under that operation, by name: the examples of the file that are none of the dataset.</summary>
    private List<(string Name, YamlMappingNode Example)> SamplesOf(string operation)
    {
        var operations = WrittenFile(out _);
        return operations.Children.TryGetValue(new YamlScalarNode(operation), out var found)
            ? [.. ((YamlMappingNode)found).Children
                .Select(example => (((YamlScalarNode)example.Key).Value!, (YamlMappingNode)example.Value))
                .Where(example => dataset.All(verified => ReplayNames.OfExample(verified.Example) != example.Item1))]
            : [];
    }

    private static YamlMappingNode Body((string Name, YamlMappingNode Example) sample, string part) =>
        (YamlMappingNode)((YamlMappingNode)sample.Example[part])["body"];

    /// <summary>The names of the request headers a sample writes, none when it writes no header.</summary>
    private static IEnumerable<string> RequestHeaders((string Name, YamlMappingNode Example) sample) =>
        ((YamlMappingNode)sample.Example["request"]).Children.TryGetValue(new YamlScalarNode("headers"), out var headers)
            ? ((YamlMappingNode)headers).Children.Keys.Cast<YamlScalarNode>().Select(name => name.Value!)
            : [];

    private static string Status((string Name, YamlMappingNode Example) sample) =>
        ((YamlScalarNode)((YamlMappingNode)sample.Example["response"])["status"]).Value!;

    private static string Scalar(YamlMappingNode body, string field) => ((YamlScalarNode)body[field]).Value!;

    /// <summary>Every scalar value a sample writes, in its request and its response.</summary>
    private static IEnumerable<string> SampleValues((string Name, YamlMappingNode Example) sample) =>
        Scalars(sample.Example).Where(value => value.Length > 3);

    private static IEnumerable<string> Scalars(YamlNode node) => node switch
    {
        YamlMappingNode mapping => mapping.Children.Values.SelectMany(Scalars),
        YamlSequenceNode sequence => sequence.Children.SelectMany(Scalars),
        YamlScalarNode { Value: { } value } => [value],
        _ => [],
    };

    /// <summary>The iban values the traffic sent: the one the sender masked, and the one it left in clear, if any.</summary>
    private IReadOnlyList<string> ReceivedIbans() => clearIban is null ? [Masked] : [Masked, clearIban];

    /// <summary>Whether this IBAN passes its mod 97 check.</summary>
    private static bool IsValidIban(string iban)
    {
        var digits = string.Concat((iban[4..] + iban[..4]).Select(character => char.IsLetter(character)
            ? (character - 'A' + 10).ToString(CultureInfo.InvariantCulture)
            : character.ToString()));
        return BigInteger.Parse(digits, CultureInfo.InvariantCulture) % 97 == 1;
    }

    private static OperationChangesViewModel OperationOf(ApiChangesViewModel changes, string key) =>
        Assert.Single(Assert.Single(changes.Comparisons).Operations, operation => operation.Key == key);

    /// <summary>« 5 échantillons de trafic · 1 240 appels représentés », or « pas de trafic observé », as the page writes the samples of an operation.</summary>
    private static string SamplesLine(OperationChangesViewModel operation)
    {
        var samples = Assert.IsType<TrafficSamplesViewModel>(operation.Samples);
        return samples.Calls == 0
            ? "pas de trafic observé"
            : $"{samples.Samples} échantillons de trafic · {Grouped(samples.Calls)} appels représentés";
    }

    private static string Grouped(int number) => number.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', ' ');

    /// <summary>The text with every non-breaking space read as a space.</summary>
    private static string Normalized(string text) => text.Replace('\u202F', ' ').Replace('\u00A0', ' ');

    private static DateTimeOffset At(string day, string time) =>
        DateTimeOffset.ParseExact(day + " " + time, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    /// <summary>The internal view of the catalogue, kept in memory.</summary>
    private sealed class KeptCatalogue : ICatalogueStoreGateway, IKeptCatalogueGateway
    {
        private InternalCatalogue? kept;

        public Task WriteAsync(InternalCatalogue catalogue, CancellationToken cancellationToken)
        {
            kept = catalogue;
            return Task.CompletedTask;
        }

        public Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult(kept);
    }

    /// <summary>Microcks, as the replay reads it: the examples it holds of each version, none for a version it does not hold.</summary>
    private sealed class HeldExamples : IReplayExamplesGateway
    {
        private readonly Dictionary<ApiIdentity, IReadOnlyList<ReplayableExample>> held = [];

        public void Hold(ApiIdentity api, IReadOnlyList<ReplayableExample> examples) => held[api] = examples;

        public ValueTask<IReadOnlyList<ReplayableExample>> ExamplesOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            ValueTask.FromResult(held.GetValueOrDefault(api) ?? []);
    }

    /// <summary>The counts every replica kept in the shared store, as Test design sums them: the calls of each operation of each API.</summary>
    private sealed class CountedCalls : IDesignOperationTraffic
    {
        private readonly Dictionary<ApiIdentity, Dictionary<string, int>> calls = [];

        public void Count(ApiIdentity api, string operation, int count)
        {
            if (!calls.TryGetValue(api, out var operations))
            {
                calls[api] = operations = [];
            }

            operations[operation] = count;
        }

        public ValueTask<IReadOnlyList<PublishedApiOperationCalls>> CountSinceAsync(DateTimeOffset oldestKept, CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<PublishedApiOperationCalls>>([
                .. calls.Select(api => new PublishedApiOperationCalls(api.Key, [.. api.Value.Select(operation => new PublishedOperationCallCount(operation.Key, operation.Value, []))])),
            ]);
    }

    /// <summary>
    /// The forge of acme/payments-contracts: the pull request that proposes the version, open on it, and every delivery handed
    /// to it recorded instead of opened, the replay then found from its branch; the language of the pull requests of the team.
    /// </summary>
    private sealed class RecordedForge : IRepositoryPullRequestsGateway, ITeamSpaceSettings
    {
        private readonly Dictionary<BranchName, Uri> branches = [];

        public List<Domain.Proposal.PullRequestDelivery> Deliveries { get; } = [];

        public OpenPullRequest? Proposing { get; set; }

        public string Language { get; set; } = "en";

        public ValueTask<Uri> OpenAsync(Domain.Proposal.PullRequestDelivery delivery, CancellationToken cancellationToken)
        {
            Deliveries.Add(delivery);
            var opened = new Uri($"https://github.com/{delivery.Base().Repository.Value}/pull/{100 + Deliveries.Count}");
            branches[delivery.Branch()] = opened;
            return ValueTask.FromResult(opened);
        }

        public ValueTask<Uri?> AddressOfAsync(RepositoryName repository, BranchName head, CancellationToken cancellationToken) =>
            ValueTask.FromResult(branches.GetValueOrDefault(head));

        public ValueTask<Uri?> UpdateAsync(Domain.Proposal.PullRequestDelivery delivery, CancellationToken cancellationToken) =>
            throw new NotSupportedException("No scenario proposes a version again.");

        public ValueTask<IReadOnlyList<OpenPullRequest>> OpenOnAsync(RepositoryName repository, CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<OpenPullRequest>>(Proposing is { } open ? [open] : []);

        public ValueTask<IReadOnlyList<PullRequestContract>> ContractsOfAsync(RepositoryName repository, OpenPullRequest pullRequest, CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<PullRequestContract>>([]);

        public ValueTask<PullRequestOutcome?> OutcomeOfAsync(RepositoryName repository, int number, CancellationToken cancellationToken) =>
            ValueTask.FromResult<PullRequestOutcome?>(null);

        public ValueTask<string> PullRequestLanguageOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => ValueTask.FromResult(Language);

        public ValueTask<GenerationSettings> GenerationAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<GenerationSettings?> GenerationIfSeededAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<IReadOnlyList<DictionaryValues>> DictionariesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<AiChoice> AiChoiceOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<DisabledAlgorithms> DisabledAlgorithmsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class SetClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
