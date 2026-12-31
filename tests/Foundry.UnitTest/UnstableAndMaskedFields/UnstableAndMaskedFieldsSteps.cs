using Foundry.UnitTest.Authorization;
// Bindings of unstable-and-masked-fields.feature (and of confidence-score.feature S11, which reuses them): the scenarios
// enter through Test design's ProposeTrafficExamplesUseCase, which reads the candidates of TrafficCandidates and, for a
// masked value, the generation settings of Team context's published ITeamSpaceSettings, wired as the composition
// root wires them; they read the proposal back through RetrieveProposalUseCase and the written examples through the
// IApiExamplesWriterGateway port (WrittenExamples). The exchanges come from Traffic observation's
// ListObservedExchangesUseCase over an in-memory log, the contract from an in-memory Microcks (PaymentsContract), the
// team's seed and dictionaries from an in-memory team folder. Scenario names start with their number (S1_, S2_).
using Foundry.Application.TeamSpace;
using System.Globalization;
using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TeamSpace;
using Foundry.UnitTest.TrafficDeduplication;
using Foundry.UnitTest.TrafficReception;
using Reqnroll;
using Foundry.Infrastructure.Design;

namespace Foundry.UnitTest.UnstableAndMaskedFields;

[Binding]
public sealed partial class UnstableAndMaskedFieldsSteps
{
    private const string ProposalName = "traffic-payments";
    private const string MaskedValueToComplete = "MaskedValueToComplete";
    private const string Untraced = "non tracée";
    private const string ObservedTemplate = "ObservedTemplate";

    private static readonly TeamSpaceId PaymentsTeam = new("payments-team");
    private static readonly ApiIdentity PaymentsApi = ApiIdentity.Of("Payments API", "1.0");

    private readonly InMemoryObservedCalls traffic = new();
    private readonly InMemoryContracts contracts = new();
    private readonly InMemoryContractReader contractReader = new();
    private readonly InMemoryProposalRepository proposals = new();
    private readonly InMemoryTeamFolder teamFolder = new();
    private readonly WrittenExamples written = new();
    private readonly ProposeTrafficExamplesUseCase proposeTrafficExamples;
    private readonly RetrieveProposalUseCase retrieveProposal;

    private ProposalReviewViewModel? proposal;

    public UnstableAndMaskedFieldsSteps()
    {
        proposeTrafficExamples = new ProposeTrafficExamplesUseCase(
            new TrafficCandidateSources(TrafficProposalWiring.Sources(contracts, contractReader, traffic), new NoGraphQlTraffic()),
            written,
            new TeamGenerationSettings(new TeamSpaceSettings(teamFolder, new NoTeamAiChoices())),
            new SeededDrawSource(), Contributor.OfTheTeam);
        retrieveProposal = new RetrieveProposalUseCase(proposals, Contributor.OfTheTeam);
    }

    [Given(@"^payments-team a la graine (\d+)$")]
    public void PaymentsTeamHasTheSeed(int seed) => teamFolder.Configure(PaymentsTeam, seed.ToString(CultureInfo.InvariantCulture));

    [Given(@"^payments-team n'a pas de graine$")]
    public void PaymentsTeamHasNoSeed() => teamFolder.ConfigureWithoutSeed(PaymentsTeam);

    [Given(@"^Payments API 1\.0, commune, dont « GET /payments/\{id\} » répond 200 un paiement .*$")]
    public void PaymentsApiIsImported()
    {
        var document = new ContractDocument("Payments API-1.0.yaml", "contrat Payments API 1.0 de Microcks");
        contracts.ImportApi(PaymentsApi, document);
        contractReader.Prepare(document.Name, PaymentsContract.Contract());
    }

    [Given(@"^le dictionnaire « ([^»]+) » de payments-team donne « ([^»]+) » et « ([^»]+) » pour « ([^»]+) »$")]
    public void TheTeamDictionaryGives(string file, string first, string second, string field) =>
        teamFolder.AddDictionary(PaymentsTeam, file, field, [first, second]);

    [Given(@"^payments-team a observé (\d+) lectures « GET (/payments/[^»]+) » répondant 200 le status « ([^»]+) », chacune avec un createdAt et un requestId nouveaux$")]
    public void ReadsRenewingCreatedAtAndRequestId(int calls, string path, string status)
    {
        for (var call = 0; call < calls; call++)
        {
            var createdAt = new DateTimeOffset(2026, 12, 4, 9, 0, 0, TimeSpan.Zero).AddSeconds(call).ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
            traffic.Receive(PaymentsTeam, 1, "GET " + path, 200, string.Empty, Payment(path, status, createdAt, RequestId(call)));
        }
    }

    [Given(@"^payments-team a observé (\d+) lectures « GET (/payments/[^»]+) » répondant 200 le status « ([^»]+) », chacune avec le createdAt « ([^»]+) » et un requestId nouveau$")]
    public void ReadsKeepingCreatedAt(int calls, string path, string status, string createdAt)
    {
        for (var call = 0; call < calls; call++)
        {
            traffic.Receive(PaymentsTeam, 1, "GET " + path, 200, string.Empty, Payment(path, status, createdAt, RequestId(call)));
        }
    }

    [Given(@"^payments-team a observé (\d+) lectures « GET (/payments/[^»]+) » répondant 200 le status « ([^»]+) » et le createdAt « ([^»]+) », dont le requestId vaut tour à tour « ([^»]+) » et « ([^»]+) »$")]
    public void ReadsAlternatingRequestIds(int calls, string path, string status, string createdAt, string first, string second)
    {
        for (var call = 0; call < calls; call++)
        {
            traffic.Receive(PaymentsTeam, 1, "GET " + path, 200, string.Empty, Payment(path, status, createdAt, call % 2 == 0 ? first : second));
        }
    }

    [Given(@"^payments-team a observé (\d+) créations « POST /payments » répondant 201, dont le corps envoie « customer\.email » « ([^»]+) », « customer\.name » « ([^»]+) » et « iban » « ([^»]+) »$")]
    public void Creations(int calls, string email, string name, string iban)
    {
        var body = new JsonObject
        {
            ["customer"] = new JsonObject { ["email"] = email, ["name"] = name },
            ["iban"] = iban,
        };
        traffic.Receive(PaymentsTeam, calls, "POST /payments", 201, Compact(body), """{"id":"P-1","status":"PENDING"}""");
    }

    [Given(@"^payments-team a observé (\d+) lectures « GET (/payments/[^»]+) » répondant 200, dont le corps porte « ([^»]+) » qui vaut « ([^»]+) »$")]
    public void ReadsCarryingAText(int calls, string path, string field, string text)
    {
        var body = new JsonObject { ["id"] = path[(path.LastIndexOf('/') + 1)..], ["status"] = "PAID" };
        var names = field.Split('.');
        names[..^1].Aggregate(body, (parent, name) => (JsonObject)(parent[name] = new JsonObject()))[names[^1]] = text;
        traffic.Receive(PaymentsTeam, calls, "GET " + path, 200, string.Empty, Compact(body));
    }

    [When(@"^Claire demande les exemples de Payments API 1\.0 depuis le trafic$")]
    public async Task ClaireAsksForTheExamplesFromTraffic()
    {
        await proposeTrafficExamples.HandleAsync(new ProposeTrafficExamplesQuery(ProposalName, PaymentsTeam, PaymentsApi), TestContext.Current.CancellationToken).SubmittedIn(proposals, TestContext.Current.CancellationToken);
        proposal = await retrieveProposal.HandleAsync(new RetrieveProposalQuery(new ProposalId(ProposalName), PaymentsTeam), TestContext.Current.CancellationToken);
    }

    [Then(@"^l'exemple proposé de « ([^»]+) » répond :$")]
    public void TheProposedExampleAnswers(string operation, DataTable expected)
    {
        var body = written.Only(operation).Response().Payload?.Body?.Json ?? throw new Xunit.Sdk.XunitException("no response body of " + operation);
        var item = Item(operation);
        foreach (var row in expected.Rows)
        {
            var field = row["champ"];
            Assert.Equal(row["valeur"], Member(body, field));
            Assert.Equal(row["origine"], Origin(item, "response.body." + field));
        }
    }

    [Then(@"^dans l'exemple proposé de « ([^»]+) », « ([^»]+) » est une adresse du domaine example\.com$")]
    public void TheFieldIsAnAddressOfExampleCom(string operation, string field) =>
        Assert.Matches(ExampleComAddress(), RequestMember(operation, field));

    [Then(@"^dans l'exemple proposé de « ([^»]+) », « ([^»]+) » est un IBAN dont la clé de contrôle mod 97 est valide$")]
    public void TheFieldIsAnIbanWithAValidKey(string operation, string field)
    {
        var iban = RequestMember(operation, field).Replace(" ", string.Empty, StringComparison.Ordinal);
        Assert.Matches(IbanShape(), iban);
        var digits = string.Concat((iban[4..] + iban[..4]).Select(character =>
            char.IsAsciiDigit(character) ? character.ToString() : (character - 'A' + 10).ToString(CultureInfo.InvariantCulture)));
        Assert.Equal(BigInteger.One, BigInteger.Parse(digits, CultureInfo.InvariantCulture) % 97);
    }

    [Then(@"^l'origine de « ([^»]+) » et de « ([^»]+) » est « ([^»]+) »$")]
    public void TheOriginsOfBothFieldsAre(string first, string second, string origin)
    {
        var item = Item("POST /payments");
        Assert.Equal(origin, Origin(item, "request.body." + first));
        Assert.Equal(origin, Origin(item, "request.body." + second));
    }

    [Then(@"^aucun champ de l'exemple proposé de « ([^»]+) » n'est signalé à compléter$")]
    public void NoFieldIsFlaggedToComplete(string operation) => Assert.Empty(ToComplete(Item(operation)));

    [Then(@"^dans l'exemple proposé de « ([^»]+) », (\d+) champ est signalé à compléter : « ([^»]+) »$")]
    public void OneFieldIsFlaggedToComplete(string operation, int count, string path)
    {
        var flagged = ToComplete(Item(operation));
        Assert.Equal([path], flagged);
        Assert.Equal(count, flagged.Count);
    }

    [Then(@"^dans l'exemple proposé de « ([^»]+) », « ([^»]+) » garde la valeur reçue « ([^»]+) »$")]
    public void TheFieldKeepsTheReceivedValue(string operation, string field, string received)
    {
        Assert.Equal(received, RequestMember(operation, field));
        Assert.Equal("traffic masked", Origin(Item(operation), "request.body." + field));
    }

    [Then(@"^dans l'exemple proposé de « ([^»]+) », « ([^»]+) » vaut « ([^»]+) » ou « ([^»]+) », d'origine « ([^»]+) »$")]
    public void TheFieldIsOneOf(string operation, string field, string first, string second, string origin)
    {
        Assert.Contains(RequestMember(operation, field), new[] { first, second });
        Assert.Equal(origin, Origin(Item(operation), "request.body." + field));
    }

    [Then(@"^dans l'exemple proposé de « ([^»]+) », seul « ([^»]+) » est signalé comme expression observée et garde la valeur reçue « ([^»]+) »$")]
    public void OnlyTheFieldIsNotedAsAnObservedTemplate(string operation, string field, string received)
    {
        Assert.Equal(["response.body." + field], Item(operation).Notes.Where(note => note.Reason == ObservedTemplate).Select(note => note.Path));
        var body = written.Only(operation).Response().Payload?.Body?.Json ?? throw new Xunit.Sdk.XunitException("no response body of " + operation);
        Assert.Equal(received, Member(body, field));
    }

    [Then(@"^la proposition indique qu'il manque une graine pour remplacer les valeurs masquées$")]
    public void TheProposalTellsASeedIsMissing() =>
        Assert.Equal(["MaskedValuesWithoutSeed"], proposal!.Notes.Select(note => note.Reason));

    // confidence-score.feature S11: every value of a traffic item is weighed.
    [Then(@"^le score de confiance de l'exemple proposé de « ([^»]+) » est (\d\.\d{2}), détaillé :$")]
    public void TheConfidenceScoreIs(string operation, string score, DataTable expected)
    {
        var confidence = Item(operation).Confidence;
        Assert.Equal(score, confidence.Score()?.ToString(CultureInfo.InvariantCulture));
        var contributions = confidence.Contributions();
        var shares = confidence.Shares.Select((share, index) => new[]
        {
            share.Kind.Text(),
            share.Values.ToString(CultureInfo.InvariantCulture),
            contributions[index].ToString(CultureInfo.InvariantCulture),
        }).ToList();
        Assert.Equal([.. expected.Rows.Select(row => new[] { row["origine"], row["valeurs"], row["contribution"] })], shares);
    }

    private ProposalReviewViewModel.Item Item(string operation) =>
        proposal!.Items.FirstOrDefault(item => item.Key.Operation.Value == operation)
            ?? throw new Xunit.Sdk.XunitException("no item of " + operation + " in " + proposal);

    private string RequestMember(string operation, string field) =>
        Member(written.Only(operation).Request().Body?.Json ?? throw new Xunit.Sdk.XunitException("no request body of " + operation), field);

    /// <summary>The origin of the value at that path, or « non tracée » when none is traced.</summary>
    private static string Origin(ProposalReviewViewModel.Item item, string path) =>
        item.Values.FirstOrDefault(value => value.Path == path)?.Origin() ?? Untraced;

    private static List<string> ToComplete(ProposalReviewViewModel.Item item) =>
        [.. item.Notes.Where(note => note.Reason == MaskedValueToComplete).Select(note => note.Path)];

    /// <summary>The text of the string member at that dotted path of a JSON body.</summary>
    private static string Member(string body, string field)
    {
        var node = field.Split('.').Aggregate(JsonNode.Parse(body), (parent, name) => parent?[name]);
        return node?.GetValue<string>() ?? throw new Xunit.Sdk.XunitException(field + " in " + body);
    }

    private static string Payment(string path, string status, string createdAt, string requestId) =>
        Compact(new JsonObject
        {
            ["id"] = path[(path.LastIndexOf('/') + 1)..],
            ["status"] = status,
            ["createdAt"] = createdAt,
            ["requestId"] = requestId,
        });

    /// <summary>A request id of its own for each call, the same on every run.</summary>
    private static string RequestId(int call) => new Guid(call, 0x1d2e, 0x4f3a, 0x9b, 0x8c, 0x7d, 0x6e, 0x5f, 0x40, 0x31, 0x22).ToString();

    private static string Compact(JsonNode body) =>
        body.ToJsonString(new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });

    [GeneratedRegex("^[a-z0-9.-]+@example\\.com$")]
    private static partial Regex ExampleComAddress();

    [GeneratedRegex("^[A-Z]{2}[0-9]{2}[A-Z0-9]{11,30}$")]
    private static partial Regex IbanShape();
}
