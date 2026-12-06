// Bindings of dictionaries.feature, from scripts/migration/steps2reqnroll.py on DictionariesSteps.java: Claire's team space
// with an in-memory team folder holding her dictionaries, generating through GenerateExamplesUseCase and reading the values,
// their origins and the proposal's notes in the review (RetrieveProposalUseCase). The CSV and YAML files themselves are read
// by the infrastructure tests. Scenario names start with their number (S1_…S3_).
using System.Globalization;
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

namespace Foundry.UnitTest.Dictionaries;

[Binding]
public sealed class DictionariesSteps
{
    private const string UnusedDictionary = "UnusedDictionary";

    private static readonly TeamSpaceId ClaireTeam = new("payments-team");
    private static readonly Dictionary<string, string> Origins = new() { ["dictionnaire pastry-names.csv"] = "dictionary pastry-names.csv" };

    private readonly InMemoryTeamFolder teamFolder = new();
    private readonly InMemoryContractReader contractReader = new();
    private readonly InMemoryProposalRepository proposals = new();
    private readonly GenerateExamplesUseCase generateExamples;
    private readonly RetrieveProposalUseCase retrieveProposal;

    private RestContract? contract;
    private ProposalReviewViewModel? review;
    private ProposalReviewViewModel? previousReview;

    public DictionariesSteps()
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

    [Given(@"^l'équipe de Claire a la graine (\d+) pour ses dictionnaires$")]
    public void ClairesTeamHasTheSeed(string seed) => teamFolder.Configure(ClaireTeam, seed);

    [Given(@"^son dictionnaire « ([^»]+) » vise le champ « ([^»]+) » avec (?!\d+ numéros)(.+)$")]
    public void HerDictionaryTargetsTheFieldWith(string dictionary, string field, string values) =>
        teamFolder.AddDictionary(ClaireTeam, dictionary, field, Names(values));

    [Given(@"^son dictionnaire « ([^»]+) » vise le champ « ([^»]+) » avec (\d+) numéros de TVA$")]
    public void HerDictionaryTargetsTheFieldWithVatNumbers(string dictionary, string field, int count) =>
        teamFolder.AddDictionary(
            ClaireTeam,
            dictionary,
            field,
            [.. Enumerable.Range(1, count).Select(number => "FR" + number.ToString("D2", CultureInfo.InvariantCulture) + 404833048L.ToString("D9", CultureInfo.InvariantCulture))]);

    // S1_Claire obtient des noms de pâtisserie tirés de pastry-names.csv
    [Given(@"^l'API Pastry 2.0 où « lire une pâtisserie » répond un « name » sans exemple$")]
    public void ApiPastryWhoseNameDeclaresNoExample() => Prepare(DictionaryContracts.PastryWithoutNameExample());

    [When(@"Claire génère")]
    public void ClaireGenerates() => review = Generate("dictionaries-1");

    [Then(@"^« ([^»]+) » vaut (.+) ou ([^ ]+) dans l'exemple de « ([^»]+) »$")]
    public void TheFieldIsOneOfInTheExampleOf(string field, string some, string last, string operation)
    {
        var expected = Names(some + ", " + last);
        var name = Text(ResponseValue(DictionaryContracts.Operation(operation), field));
        Assert.True(expected.Contains(name), name + " parmi " + string.Join(", ", expected));
    }

    [Then(@"^l'origine de « ([^»]+) » est « ([^»]+) »$")]
    public void TheOriginOfTheFieldIs(string field, string origin) =>
        Assert.Equal(Origins[origin], ResponseValue(DictionaryContracts.ReadPastry, field).Origin());

    // S2_Claire obtient le code postal 59140 à la génération qui suit son ajout
    [Given(@"^l'Order API 1.3 où « créer une commande » reçoit un « customer.postalCode » sans exemple$")]
    public void OrderApiWhosePostalCodeDeclaresNoExample() => Prepare(DictionaryContracts.Order());

    [Given(@"Claire a déjà généré une fois")]
    public void ClaireHasGeneratedOnce() => previousReview = Generate("dictionaries-1");

    [When(@"^l'équipe remplace (\S+) par (\S+) dans « ([^»]+) » et Claire relance la génération$")]
    public void TheTeamReplacesTheValueAndClaireGeneratesAgain(string before, string after, string dictionary)
    {
        teamFolder.ReplaceDictionaryValue(ClaireTeam, dictionary, before, after);
        review = Generate("dictionaries-2");
    }

    [Then(@"^« ([^»]+) » passe de (\S+) à (\S+) dans l'exemple de « ([^»]+) »$")]
    public void TheFieldChangesFromToInTheExampleOf(string field, string before, string after, string operation)
    {
        var key = DictionaryContracts.Operation(operation);
        Assert.Equal(before, Text(Value(Item(previousReview!, key), "request.body." + field)));
        Assert.Equal(after, Text(Value(Item(review!, key), "request.body." + field)));
    }

    // S3_Claire voit vat-numbers.yaml signalé inutilisé
    [Given(@"^l'Order API 1.3, sans champ « vatNumber »$")]
    public void OrderApiWithoutVatNumber() => Prepare(DictionaryContracts.Order());

    [Then(@"^(\d+) dictionnaire est signalé inutilisé$")]
    public void DictionariesAreReportedUnused(int count) => Assert.Equal(count, UnusedDictionaries().Count);

    [Then(@"^« ([^»]+) » est signalé inutilisé avec le champ visé « ([^»]+) »$")]
    public void TheDictionaryIsReportedUnusedWithItsField(string dictionary, string field) =>
        Assert.Equal([new List<string> { dictionary, field }], UnusedDictionaries().Select(note => note.Parameters.ToList()));

    private static ProposalReviewViewModel.Item Item(ProposalReviewViewModel generation, OperationKey operation) =>
        generation.Items.FirstOrDefault(item => item.Key.Operation == operation)
            ?? throw new Xunit.Sdk.XunitException("aucun exemple pour " + operation.Value);

    private static ValueProvenance Value(ProposalReviewViewModel.Item item, string path) =>
        item.Values.FirstOrDefault(traced => traced.Path == path)
            ?? throw new Xunit.Sdk.XunitException("aucune valeur en " + path + " : " + item.Values);

    private static string Text(ValueProvenance value)
    {
        var json = value.Value();
        Assert.True(json.StartsWith('"') && json.EndsWith('"'), "une chaîne JSON : " + json);
        return json[1..^1];
    }

    private static List<string> Names(string list) => JavaSplit.CommaNames(list);

    private void Prepare(RestContract restContract)
    {
        contract = restContract;
        contractReader.Prepare(DictionaryContracts.Document(contract).Name, contract);
    }

    private ProposalReviewViewModel Generate(string proposalId)
    {
        generateExamples.Generate(new GenerateExamplesCommand(proposalId, ClaireTeam, DictionaryContracts.Document(contract!)));
        return retrieveProposal.Handle(new RetrieveProposalQuery(new ProposalId(proposalId), ClaireTeam));
    }

    private List<ProposalNote> UnusedDictionaries() => [.. review!.Notes.Where(note => UnusedDictionary == note.Reason)];

    private ValueProvenance ResponseValue(OperationKey operation, string field) => Value(Item(review!, operation), "response.body." + field);

    /// <summary>The Java scenario wrote <c>api.displayName()</c> as the content of the examples file.</summary>
    private sealed class NameWriter : IApiExamplesWriterGateway
    {
        public string Write(ApiIdentity api, ExampleSet examples) => api.DisplayName();
    }
}
