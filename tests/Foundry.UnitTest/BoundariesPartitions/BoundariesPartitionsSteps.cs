// Bindings of boundaries-partitions.feature: the generation scenarios enter through ProposeContractExamplesUseCase with the
// catalogue Foundry loads at start-up (LoadAlgorithmCatalogUseCase), and read the examples written and the proposal under
// review; the start-up scenario enters through LoadAlgorithmCatalogUseCase. Scenario names start with their number
// (S1_…S6_).
using Foundry.Application.TeamSpace;
using System.Globalization;
using System.Text.RegularExpressions;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.DeclaredErrors;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TeamSpace;
using Reqnroll;
using Foundry.Infrastructure.Design;

namespace Foundry.UnitTest.BoundariesPartitions;

[Binding]
public sealed class BoundariesPartitionsSteps
{
    private const string SuccessStatus = "200";
    private static readonly TeamSpaceId TeamSpace = new("default");
    private static readonly ProposalId Proposal = new("proposal-12");

    private static readonly Dictionary<string, Technique> Techniques = new()
    {
        ["valeurs limites"] = Technique.BoundaryValues,
        ["partitions d'équivalence"] = Technique.EquivalencePartitions,
    };

    private readonly InMemoryProposalRepository proposals = new();
    private readonly RecordingApiExamplesWriter writer = new();
    private readonly InMemoryContractReader contractReader = new();
    private readonly RetrieveProposalUseCase retrieveProposal;

    private string field = "";
    private IReadOnlyList<DeclaredAlgorithm> declared = [];
    private AlgorithmCatalog? startedCatalog;
    private DuplicateAlgorithmException? startRefusal;
    private IReadOnlyList<string> switchedOff = [];

    public BoundariesPartitionsSteps()
    {
        retrieveProposal = new RetrieveProposalUseCase(proposals);
    }

    // S1_Claire obtient chaque borne du prix et la valeur juste à l'extérieur
    [Given(@"^une opération qui déclare les réponses (\d+) et (\d+) et un champ « ([^»]+) » déclaré entre ([\d.]+) et ([\d.]+)$")]
    public void AFieldBetween(string success, string error, string fieldName, string minimum, string maximum) =>
        Prepare(success, error, fieldName, ShopContractMother.NumberBetween(minimum, maximum));

    [Given(@"^l'équipe a désactivé « ([^»]+) » dans sa configuration$")]
    public void TheTeamSwitchedOff(string algorithm) => switchedOff = [algorithm];

    [When(@"^Claire génère avec la technique « ([^»]+) »$")]
    public async Task ClaireGeneratesWith(string technique)
    {
        var catalog = new LoadAlgorithmCatalogUseCase(InMemoryAlgorithmDeclarations.OfTheCore()).Handle(new LoadAlgorithmCatalogQuery());
        var generateExamples = ContractExampleProposals.Of(
            new TeamGenerationSettings(new TeamSpaceSettings(SeededTeamFolder(), new NoTeamAiChoices())),
            contractReader,
            writer,
            new ProposalSubmissions(new SubmitProposalUseCase(proposals)),
            catalog,
            new SeededDrawSource());
        Assert.True(Techniques.TryGetValue(technique, out var selected), "technique connue des scénarios : " + technique);
        await generateExamples.HandleAsync(new GenerateExamplesCommand(Proposal.Value, TeamSpace, ShopContractMother.Document, [selected!]), TestContext.Current.CancellationToken);
    }

    [Then(@"^quatre exemples sont produits pour « ([^»]+) » :$")]
    public void FourExamplesAreProduced(string fieldName, Table expected)
    {
        // The examples are compared as a map: their order is not asserted, and
        // a value that comes twice keeps its last validity.
        var validityByValue = new Dictionary<string, string>();
        foreach (var row in expected.Rows)
        {
            validityByValue[row["valeur"]] = row["validité"];
        }
        var produced = new Dictionary<string, string>();
        foreach (var example in FieldExamples(fieldName))
        {
            produced[FieldValue(fieldName, example)] = SuccessStatus == example.Response().Status ? "valide" : "invalide";
        }
        Assert.Equal(4, validityByValue.Count);
        Assert.Equal(validityByValue, produced);
    }

    [Then(@"^les exemples invalides sont associés à la réponse (\d+) déclarée$")]
    public void InvalidExamplesTakeTheDeclaredResponse(string status)
    {
        var invalid = FieldExamples(field).Where(example => SuccessStatus != example.Response().Status).ToList();
        Assert.False(invalid.Count == 0, "des exemples invalides sont produits");
        foreach (var example in invalid)
        {
            Assert.Equal(status, example.Response().Status);
        }
    }

    [Then(@"^chacun cite « ([^»]+) »$")]
    public async Task EachCitesTheAlgorithm(string algorithm)
    {
        var review = await CurrentReview();
        Assert.False(review.Items.Count == 0, "la proposition contient des exemples");
        foreach (var item in review.Items)
        {
            Assert.Equal(AlgorithmRef(algorithm), item.Algorithm);
        }
    }

    // S2_Claire obtient un seul représentant par partition de la taille
    [Given(@"^une opération qui déclare les réponses (\d+) et (\d+) et un champ « ([^»]+) » limité à (\w+), (\w+) et (\w+)$")]
    public void AFieldAmong(string success, string error, string fieldName, string first, string second, string third) =>
        Prepare(success, error, fieldName, ShopContractMother.StringAmong(first, second, third));

    [Then(@"^un seul exemple valide représente la classe, avec « ([^»]+) »$")]
    public void OneValidRepresentative(string value)
    {
        var valid = FieldExamples(field)
            .Where(example => SuccessStatus == example.Response().Status)
            .Select(example => FieldValue(field, example))
            .ToList();
        Assert.Equal(["\"" + value + "\""], valid);
    }

    [Then(@"^un exemple invalide hors de l'enum, avec « ([^»]+) », est associé à la réponse (\d+) déclarée$")]
    public void OneInvalidValueOnTheDeclaredResponse(string value, string status)
    {
        var invalid = FieldExamples(field).Where(example => SuccessStatus != example.Response().Status).ToList();
        Assert.Equal(["\"" + value + "\""], invalid.Select(example => FieldValue(field, example)).ToList());
        Assert.Equal(status, invalid[0].Response().Status);
    }

    // S3_Claire voit qu'une quantité sans bornes n'est pas couverte
    [Given(@"^une opération qui déclare les réponses (\d+) et (\d+) et un champ « ([^»]+) » sans minimum ni maximum$")]
    public void AFieldWithoutBounds(string success, string error, string fieldName) =>
        Prepare(success, error, fieldName, ShopContractMother.UnboundedInteger());

    [Then(@"^aucun exemple de borne n'est produit pour « ([^»]+) »$")]
    public void NoBoundaryExample(string fieldName)
    {
        Assert.NotNull(writer.Written);
        Assert.Empty(FieldExamples(fieldName));
    }

    [Then(@"la technique désactivée ne produit aucun exemple")]
    public void NoExampleAtAll()
    {
        Assert.NotNull(writer.Written);
        Assert.True(writer.Written.IsEmpty(), "la technique désactivée ne tourne pas");
    }

    [Then(@"^le rapport indique « ([^»]+) » comme non couvert par « ([^»]+) »$")]
    public async Task TheReportShowsTheFieldUncovered(string fieldName, string algorithm)
    {
        var review = await CurrentReview();
        Assert.True(
            review.Uncovered.Any(gap =>
                ShopContractMother.Operation == gap.Location.Operation
                && fieldName == gap.Location.Field
                && AlgorithmRef(algorithm) == gap.Cause.Provenance.Algorithm()),
            "non couvert attendu pour " + fieldName);
    }

    // S4_Foundry refuse de démarrer avec deux algorithmes identiques
    [Given(@"^deux algorithmes déclarant « ([^»]+) », depuis « ([^»]+) » et « ([^»]+) »$")]
    public void TwoAlgorithmsDeclaring(string algorithm, string firstSource, string secondSource)
    {
        var reference = AlgorithmRef(algorithm);
        declared =
        [
            new DeclaredAlgorithm(new Declaring(reference), new AlgorithmSource(firstSource)),
            new DeclaredAlgorithm(new Declaring(reference), new AlgorithmSource(secondSource)),
        ];
    }

    [When(@"Foundry démarre")]
    public void FoundryStarts()
    {
        try
        {
            startedCatalog = new LoadAlgorithmCatalogUseCase(new InMemoryAlgorithmDeclarations(declared)).Handle(new LoadAlgorithmCatalogQuery());
        }
        catch (DuplicateAlgorithmException refusal)
        {
            startRefusal = refusal;
        }
    }

    [Then(@"le démarrage échoue")]
    public void TheStartFails()
    {
        Assert.NotNull(startRefusal);
        Assert.Null(startedCatalog);
    }

    [Then(@"^le message nomme « ([^»]+) » et « ([^»]+) »$")]
    public void TheMessageNamesBothSources(string firstSource, string secondSource)
    {
        // The message text lives in the message files of the API: the composition root's test asserts it.
        Assert.NotNull(startRefusal);
        Assert.Equal(
            new HashSet<string> { firstSource, secondSource },
            new HashSet<string> { startRefusal.FirstSource().Name, startRefusal.SecondSource().Name });
    }

    private static AlgorithmReference AlgorithmRef(string text)
    {
        var separator = text.LastIndexOf(" v", StringComparison.Ordinal);
        return new AlgorithmReference(text[..separator], int.Parse(text[(separator + 2)..], CultureInfo.InvariantCulture));
    }

    private static Regex FieldPattern(string fieldName) =>
        new("\\A\\{\"" + Regex.Escape(fieldName) + "\":(.+)\\}\\z", RegexOptions.None, TimeSpan.FromSeconds(5));

    private static string FieldValue(string fieldName, Example example)
    {
        var match = FieldPattern(fieldName).Match(example.Request().Body!.Json);
        Assert.True(match.Success, example.Name());
        return match.Groups[1].Value;
    }

    /// <summary>The team space of these scenarios has a seed (story #32): no outcome of story #12 depends on its value.</summary>
    private InMemoryTeamFolder SeededTeamFolder()
    {
        var folder = new InMemoryTeamFolder();
        folder.Configure(TeamSpace, "4211");
        folder.SwitchOff(TeamSpace, [.. switchedOff]);
        return folder;
    }

    private void Prepare(string success, string error, string fieldName, SchemaSpecification schema)
    {
        Assert.Equal(SuccessStatus, success);
        field = fieldName;
        contractReader.Prepare(ShopContractMother.Document.Name, ShopContractMother.WithField(fieldName, schema, success, error));
    }

    /// <summary>The examples of the selected technique that set the field.</summary>
    private List<Example> FieldExamples(string fieldName)
    {
        Assert.NotNull(writer.Written);
        var pattern = FieldPattern(fieldName);
        return
        [
            .. writer.Written.Stream()
                .Where(example => example.Technique() != Technique.Nominal)
                .Where(example => example.Request().Body is { } body && pattern.IsMatch(body.Json)),
        ];
    }

    private async Task<ProposalReviewViewModel> CurrentReview() => await retrieveProposal.HandleAsync(new RetrieveProposalQuery(Proposal, TeamSpace), TestContext.Current.CancellationToken);

    /// <summary>An algorithm that declares a reference and designs nothing.</summary>
    private sealed record Declaring(AlgorithmReference Reference) : IDesignAlgorithm
    {
        public IReadOnlyList<DesignedValue> Values(SchemaSpecification field) => [];
    }
}
