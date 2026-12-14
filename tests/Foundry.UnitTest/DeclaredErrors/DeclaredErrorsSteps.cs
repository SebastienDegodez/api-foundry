// Bindings of declared-errors.feature: every scenario enters through ProposeContractExamplesUseCase and reads the outcome in the
// proposal review (technique of each item, notices) and in the examples handed to the APIExamples writer (request values,
// response status). Scenario names start with their number (S1_…S3_).
using Foundry.Application.TeamSpace;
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
using Reqnroll;
using Foundry.Infrastructure.Design;

namespace Foundry.UnitTest.DeclaredErrors;

[Binding]
public sealed class DeclaredErrorsSteps
{
    private static readonly TeamSpaceId TeamSpace = new("default");
    private static readonly ProposalId Proposal = new("proposal-declared-errors");

    /// <summary>The techniques as the scenarios name them, and as the review shows them.</summary>
    private static readonly Dictionary<string, string> Techniques = new()
    {
        ["erreur déclarée"] = "declared-error",
        ["nominal"] = "nominal",
    };

    /// <summary>
    /// The notices as the scenarios read them, and the reason the core returns; the message files of the API hold the text,
    /// asserted by the integration tests.
    /// </summary>
    private static readonly Dictionary<string, string> Notices = new()
    {
        ["aucune réponse d'erreur déclarée"] = "NoDeclaredErrorResponse",
    };

    private readonly InMemoryContractReader contractReader = new();
    private readonly InMemoryProposalRepository proposals = new();
    private readonly RecordingApiExamplesWriter writer = new();
    private readonly ProposeContractExamplesUseCase generateExamples;
    private readonly RetrieveProposalUseCase retrieveProposal;

    private ContractDocument? contract;
    private Example? observed;
    private List<Example>? observedNegatives;

    public DeclaredErrorsSteps()
    {
        generateExamples = ContractExampleProposals.Of(
            new TeamGenerationSettings(new TeamSpaceSettings(SeededTeamFolder(), new NoTeamAiChoices())),
            contractReader,
            writer,
            new ProposalSubmissions(new SubmitProposalUseCase(proposals)),
            AlgorithmCatalog.Of([]),
            new SeededDrawSource());
        retrieveProposal = new RetrieveProposalUseCase(proposals);
    }

    // S1_Claire obtient un exemple pour la réponse « non trouvée » déclarée
    [Given(@"^le contrat « ([^»]+) » dont l'opération « ([^»]+) » déclare une réponse « non trouvée »$")]
    public void AContractDeclaringNotFound(string contractName, string operation) =>
        Prepare(contractName, DeclaredErrorsContracts.WithNotFound(contractName, operation));

    [When(@"Claire génère les exemples")]
    public async Task ClaireGeneratesTheExamples() =>
        await generateExamples.HandleAsync(new GenerateExamplesCommand(Proposal.Value, TeamSpace, contract!), TestContext.Current.CancellationToken);

    [Then(@"^un exemple de « ([^»]+) » reproduit la réponse « non trouvée » avec une valeur absente du contrat$")]
    public void AnExampleReproducesTheNotFoundResponse(string operation)
    {
        var notFound = ExamplesOf(operation).Where(example => DeclaredErrorsContracts.NotFound == example.Response().Status).ToList();
        Assert.True(notFound.Count == 1, "un exemple reproduit la réponse « non trouvée » déclarée");
        observed = notFound[0];
        var parameters = new Dictionary<string, ExampleValue>();
        observed.Request().Parameters.ForEach((name, value) => parameters[name] = value);
        Assert.False(parameters.Count == 0, "l'exemple nomme la ressource introuvable");
        foreach (var value in parameters.Values)
        {
            Assert.NotEqual(DeclaredErrorsContracts.DeclaredPathValue(operation), value.Json);
        }
    }

    [Then(@"^cet exemple porte la technique « ([^»]+) »$")]
    public async Task ThisExampleCarriesTheTechnique(string technique)
    {
        Assert.NotNull(observed);
        Assert.Equal(Techniques[technique], await TechniqueOf(observed));
    }

    // S2_Claire obtient un négatif par contrainte du champ obligatoire au format email
    [Given(@"^le contrat « ([^»]+) » dont l'opération « ([^»]+) » exige « ([^»]+) » au format (\w+) et déclare une réponse d'erreur de validation$")]
    public void AContractRequiringAFormattedField(string contractName, string operation, string fieldPath, string format)
    {
        Prepare(contractName, DeclaredErrorsContracts.WithRequiredFormattedField(contractName, operation, fieldPath, format));
        observedNegatives = [];
    }

    [Then(@"^un exemple de « ([^»]+) » viole le format de « ([^»]+) » avec « ([^»]+) »$")]
    public void AnExampleViolatesTheFormat(string operation, string fieldPath, string value)
    {
        var member = new Regex("\"" + Regex.Escape(LeafName(fieldPath)) + "\"\\s*:\\s*\"" + Regex.Escape(value) + "\"", RegexOptions.None, TimeSpan.FromSeconds(5));
        observedNegatives!.Add(Only(operation, body => member.IsMatch(body), "un exemple donne « " + value + " » à « " + fieldPath + " »"));
    }

    [Then(@"^un exemple de « ([^»]+) » omet « ([^»]+) »$")]
    public void AnExampleOmitsTheField(string operation, string fieldPath)
    {
        // The field is omitted while the object that holds it is kept: the other negatives replace or omit that object
        // itself.
        var member = "\"" + LeafName(fieldPath) + "\"";
        var parent = new Regex("\"" + Regex.Escape(ParentName(fieldPath)) + "\"\\s*:\\s*\\{", RegexOptions.None, TimeSpan.FromSeconds(5));
        observedNegatives!.Add(Only(operation, body => parent.IsMatch(body) && !body.Contains(member, StringComparison.Ordinal), "un exemple omet « " + fieldPath + " »"));
    }

    [Then(@"chacun de ces exemples est associé à la réponse d'erreur de validation déclarée")]
    public void EachNegativeIsTiedToTheValidationErrorResponse()
    {
        Assert.Equal(2, observedNegatives!.Count);
        foreach (var example in observedNegatives)
        {
            Assert.Equal(DeclaredErrorsContracts.ValidationError, example.Response().Status);
        }
    }

    // S3_Claire n'obtient aucune erreur inventée pour une opération qui n'en déclare pas
    [Given(@"^le contrat « ([^»]+) » dont l'opération « ([^»]+) » ne déclare aucune réponse d'erreur$")]
    public void AContractWithoutErrorResponse(string contractName, string operation) =>
        Prepare(contractName, DeclaredErrorsContracts.WithoutErrorResponse(contractName, operation));

    [Then(@"^« ([^»]+) » n'a aucun exemple d'erreur$")]
    public async Task TheOperationHasNoErrorExample(string operation)
    {
        var examples = ExamplesOf(operation);
        Assert.False(examples.Count == 0, "l'opération garde son exemple nominal");
        foreach (var example in examples)
        {
            Assert.Equal(Techniques["nominal"], await TechniqueOf(example));
        }
        foreach (var example in examples)
        {
            Assert.True(example.Response().Status.StartsWith('2'), example.Name());
        }
    }

    [Then(@"^le rapport signale « ([^»]+) » pour « ([^»]+) »$")]
    public async Task TheReportSignals(string notice, string operation) =>
        Assert.Equal(
            [new ProposalReviewViewModel.Notice(DeclaredErrorsContracts.Operation(operation), Notices[notice])],
            (await Review()).Notices);

    private static string ParentName(string fieldPath) => LeafName(fieldPath[..fieldPath.LastIndexOf('.')]);

    private static string LeafName(string fieldPath) => fieldPath[(fieldPath.LastIndexOf('.') + 1)..];

    /// <summary>The team space of these scenarios has a seed (story #32): no outcome of story #10 depends on its value.</summary>
    private static InMemoryTeamFolder SeededTeamFolder()
    {
        var folder = new InMemoryTeamFolder();
        folder.Configure(TeamSpace, "4211");
        return folder;
    }

    private void Prepare(string contractName, RestContract restContract)
    {
        contract = DeclaredErrorsContracts.Document(contractName);
        contractReader.Prepare(contract.Name, restContract);
    }

    private List<Example> ExamplesOf(string operation)
    {
        var key = DeclaredErrorsContracts.Operation(operation);
        Assert.NotNull(writer.Written);
        return [.. writer.Written.Stream().Where(example => example.Operation() == key)];
    }

    private Example Only(string operation, Func<string, bool> body, string expectation)
    {
        var matching = ExamplesOf(operation)
            .Where(example => example.Request().Body is { } json && body(json.Json))
            .ToList();
        Assert.True(matching.Count == 1, expectation);
        return matching[0];
    }

    private async Task<string> TechniqueOf(Example example)
    {
        var item = (await Review()).Items.FirstOrDefault(candidate => candidate.Key.Operation == example.Operation() && candidate.Key.ItemName.Value == example.Name());
        Assert.True(item is not null, "l'exemple " + example.Name() + " est un élément de la proposition");
        return item.Technique;
    }

    private async Task<ProposalReviewViewModel> Review() => await retrieveProposal.HandleAsync(new RetrieveProposalQuery(Proposal, TeamSpace), TestContext.Current.CancellationToken);
}
