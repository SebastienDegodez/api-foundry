// Bindings of value-resolution.feature, from scripts/migration/steps2reqnroll.py on ValueResolutionSteps.java: Karim's team
// space with an in-memory team folder, generating through the GenerateExamplesUseCase and reading each example's values and
// their origins in the proposal review (RetrieveProposalUseCase). Scenario names start with their number (S1_…S4_).
using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TeamSpace;
using Foundry.UnitTest.SharedKernel;
using Reqnroll;

namespace Foundry.UnitTest.ValueResolutions;

[Binding]
public sealed partial class ValueResolutionSteps
{
    private const string Generated = "generators.format v1";
    private const string None = "aucun";

    private static readonly TeamSpaceId KarimTeam = new("orders-team");
    private static readonly Dictionary<string, ExamplesMode> Modes = new()
    {
        ["champs obligatoires seuls"] = ExamplesMode.RequiredOnly,
        ["complet"] = ExamplesMode.Complete,
    };

    private static readonly Dictionary<string, string> Origins = new() { ["contrat"] = "contract" };
    private static readonly Dictionary<string, List<string>> Reports = new()
    {
        ["rien"] = [],
        ["{} faute de champ obligatoire"] = ["NoRequiredField"],
    };

    private readonly InMemoryTeamFolder teamFolder = new();
    private readonly InMemoryContractReader contractReader = new();
    private readonly InMemoryProposalRepository proposals = new();
    private readonly GenerateExamplesUseCase generateExamples;
    private readonly RetrieveProposalUseCase retrieveProposal;

    private RestContract? contract;
    private ProposalReviewViewModel? review;
    private ProposalReviewViewModel? previousReview;

    public ValueResolutionSteps()
    {
        generateExamples = new GenerateExamplesUseCase(
            new RetrieveGenerationSettingsUseCase(teamFolder),
            contractReader,
            new NameWriter(),
            new SubmitProposalUseCase(proposals),
            AlgorithmCatalog.Of([]),
            new SeededDrawSource());
        retrieveProposal = new RetrieveProposalUseCase(proposals);
    }

    [Given(@"^l'équipe de Karim a la graine (\d+)$")]
    public void KarimsTeamHasTheSeed(string seed) => teamFolder.Configure(KarimTeam, seed);

    [Given(@"^l'équipe de Karim a la graine (\d+) et le mode « ([^»]+) »$")]
    public void KarimsTeamHasTheSeedAndMode(string seed, string mode) => teamFolder.Configure(KarimTeam, seed, Modes[mode]);

    // S1_Karim obtient le prix déclaré par le contrat plutôt qu'un prix généré
    [Given(@"^l'API Pastry 2.0 où « lire une pâtisserie » répond un « price » d'exemple ([\d.]+), compris entre ([\d.]+) et ([\d.]+)$")]
    public void ApiPastryWhosePriceDeclaresAnExample(string example, string minimum, string maximum) =>
        Prepare(ValueContracts.Pastry(example, minimum, maximum, []));

    // S1 — the dictionary half of AC-01 (story #55 makes rank 3 real)
    [Given(@"^le dictionnaire « ([^»]+) » de l'équipe de Karim donne ([\d.]+) pour « ([^»]+) »$")]
    public void KarimsTeamDictionaryGivesTheValueFor(string dictionary, string value, string field) =>
        teamFolder.AddDictionary(KarimTeam, dictionary, field, [value]);

    [When(@"Karim génère")]
    public void KarimGenerates() => review = Generate("value-resolution-1");

    [Then(@"^« ([^»]+) » vaut ([\d.]+) dans l'exemple de « ([^»]+) »$")]
    public void TheFieldIsWorthInTheExampleOf(string field, string value, string operation) =>
        Assert.Equal(value, ResponseValue(ValueContracts.Operation(operation), field).Value());

    [Then(@"^l'origine affichée de « ([^»]+) » est « ([^»]+) »$")]
    public void TheShownOriginOfTheFieldIs(string field, string origin) =>
        Assert.Equal(Origins[origin], ResponseValue(ValueContracts.ReadPastry, field).Origin());

    // S2_Karim obtient sans IA un email example.com et un IBAN à clé valide
    [Given(@"^l'Order API 1.3 où « créer une commande » reçoit « customer.email » au format email et « payment.iban », sans exemple$")]
    public void OrderApiWithAnEmailAndAnIbanWithoutExample() => Prepare(ValueContracts.Order());

    [Then(@"^« ([^»]+) » est une adresse du domaine example.com$")]
    public void TheFieldIsAnAddressOfExampleCom(string field)
    {
        var email = Text(OrderValue(field));
        Assert.True(EmailPattern().IsMatch(email), email);
    }

    [Then(@"^« ([^»]+) » est un IBAN dont la clé de contrôle mod 97 est valide$")]
    public void TheFieldIsAnIbanWithAValidKey(string field)
    {
        var iban = Text(OrderValue(field)).Replace(" ", "", StringComparison.Ordinal);
        Assert.True(IbanPattern().IsMatch(iban), iban);
        var rearranged = iban[4..] + iban[..4];
        var digits = string.Concat(rearranged.Select(character => char.IsDigit(character) ? character - '0' : character - 'A' + 10).Select(digit => digit.ToString(CultureInfo.InvariantCulture)));
        Assert.True(BigInteger.One == BigInteger.Parse(digits, CultureInfo.InvariantCulture) % 97, iban);
    }

    [Then(@"^l'origine de « ([^»]+) » et de « ([^»]+) » cite « ([^»]+) »$")]
    public void TheOriginsOfBothFieldsCite(string first, string second, string origin)
    {
        Assert.Equal(origin, OrderValue(first).Origin());
        Assert.Equal(origin, OrderValue(second).Origin());
    }

    // S3_Karim obtient des exemples minimaux ou complets selon le mode choisi
    [Given(@"^l'API Pastry 2.0 où les champs obligatoires de la pâtisserie sont « ([^»]+) » parmi name, price, description, size et status$")]
    public void ApiPastryWithTheRequiredFields(string required) =>
        Prepare(ValueContracts.Pastry("4.4", "0.01", "999.99", Names(required)));

    [Then(@"^chaque exemple de pâtisserie contient exactement les champs « ([^»]+) »$")]
    public void EachPastryExampleHoldsExactlyTheFields(string fields)
    {
        var expected = Names(fields);
        foreach (var body in PastryBodies())
        {
            Assert.Equal(expected, FieldsOf(body.Item, body.Root));
        }
    }

    [Then(@"^le rapport signale « ([^»]+) »$")]
    public void TheReportShows(string report)
    {
        var expected = Reports[report];
        foreach (var body in PastryBodies())
        {
            Assert.Equal(expected, body.Item.Notes.Where(note => note.Path == body.Root).Select(note => note.Reason));
        }
    }

    // S4_Karim retrouve les mêmes valeurs générées avec la graine 4211 inchangée
    [When(@"Karim relance la génération")]
    public void KarimGeneratesAgain()
    {
        previousReview = Generate("value-resolution-1");
        review = Generate("value-resolution-2");
    }

    [Then(@"chaque valeur générée est identique au run précédent")]
    public void EachGeneratedValueIsIdenticalToThePreviousRun()
    {
        var previous = GeneratedValues(previousReview!);
        Assert.False(previous.Count == 0, "le run précédent a généré des valeurs");
        Assert.Equal(previous, GeneratedValues(review!));
    }

    private static ValueProvenance Value(ProposalReviewViewModel.Item item, string path) =>
        item.Values.FirstOrDefault(traced => traced.Path == path)
            ?? throw new Xunit.Sdk.XunitException("aucune valeur en " + path + " : " + item.Values);

    private static string Text(ValueProvenance value)
    {
        var json = value.Value();
        Assert.True(json.StartsWith('"') && json.EndsWith('"'), "une chaîne JSON : " + json);
        return json[1..^1];
    }

    private static List<string> Names(string list) =>
        None == list ? [] : JavaSplit.CommaNames(list);

    /// <summary>The names of the fields traced directly under a body, in their order.</summary>
    private static List<string> FieldsOf(ProposalReviewViewModel.Item item, string root)
    {
        var prefix = root + ".";
        return [.. item.Values.Select(value => value.Path).Where(path => path.StartsWith(prefix, StringComparison.Ordinal))
            .Select(path => FirstSegment().Split(path[prefix.Length..])[0]).Distinct()
            .Where(name => ValueContracts.PastryFields.Contains(name))];
    }

    private static List<ValueProvenance> GeneratedValues(ProposalReviewViewModel generation) =>
        [.. generation.Items.SelectMany(item => item.Values).Where(value => Generated == value.Origin())];

    [GeneratedRegex("[.\\[]")]
    private static partial Regex FirstSegment();

    [GeneratedRegex("^[a-z0-9.-]+@example\\.com$")]
    private static partial Regex EmailPattern();

    [GeneratedRegex("^[A-Z]{2}[0-9]{2}[A-Z0-9]{11,30}$")]
    private static partial Regex IbanPattern();

    private void Prepare(RestContract restContract)
    {
        contract = restContract;
        contractReader.Prepare(ValueContracts.Document(contract).Name, contract);
    }

    private ProposalReviewViewModel Generate(string proposalId)
    {
        generateExamples.Generate(new GenerateExamplesCommand(proposalId, KarimTeam, ValueContracts.Document(contract!)));
        return retrieveProposal.Handle(new RetrieveProposalQuery(new ProposalId(proposalId), KarimTeam));
    }

    private ProposalReviewViewModel.Item Item(OperationKey operation) =>
        review!.Items.FirstOrDefault(item => item.Key.Operation == operation)
            ?? throw new Xunit.Sdk.XunitException("aucun exemple pour " + operation.Value);

    private ValueProvenance ResponseValue(OperationKey operation, string field) => Value(Item(operation), "response.body." + field);

    private ValueProvenance OrderValue(string field) => Value(Item(ValueContracts.CreateOrder), "request.body." + field);

    /// <summary>The pastry bodies of the examples: each item's request and response bodies.</summary>
    private IEnumerable<PastryBody> PastryBodies() =>
    [
        new PastryBody(Item(ValueContracts.ReadPastry), "response.body"),
        new PastryBody(Item(ValueContracts.UpdatePastry), "request.body"),
        new PastryBody(Item(ValueContracts.UpdatePastry), "response.body"),
    ];

    private sealed record PastryBody(ProposalReviewViewModel.Item Item, string Root);

    /// <summary>The Java scenario wrote <c>api.displayName()</c> as the content of the examples file.</summary>
    private sealed class NameWriter : IApiExamplesWriterGateway
    {
        public string Write(ApiIdentity api, ExampleSet examples) => api.DisplayName();
    }
}
