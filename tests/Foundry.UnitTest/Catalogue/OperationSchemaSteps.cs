// Bindings of operation-schema.feature: what an operation takes and gives (P5.3), at the use-case level. The contract of the scenario
// is described by Contract governance as a pass of the catalogue does; a double of the instance serves the page of its operations.
// The page read over HTTP, the JSON document and its agreement with the page and its Markdown are proven by Foundry.IntegrationTest
// (Cli/OperationSchemaTests).
using System.Diagnostics.CodeAnalysis;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractCompatibility;
using Reqnroll;

namespace Foundry.UnitTest.Catalogue;

[Binding]
[Scope(Tag = "operation-schema")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class OperationSchemaSteps
{
    private Instance instance = null!;
    private DescribedOperationViewModel? described;
    private Exception? refusal;

    private DescribedOperationViewModel Described => described ?? throw new InvalidOperationException("The operation was not described.", refusal);

    [Given(@"^(\S+) v(\S+) de (\S+) dans la vue interne du catalogue, dont le contrat dit :$")]
    public async Task TheCatalogueHolds(string api, string version, string team, string contract)
    {
        var texts = new PublishedContractTexts(null!, new ContractOperationsDescriptions(new YamlContractDescriptions()), NoEventOperations.Instance);
        instance = new Instance(ApiIdentity.Of(api, version), (await texts.OperationsAsync(contract, TestContext.Current.CancellationToken))!) { Owner = ApiOwner.Of([new TeamSpaceId(team)]) };
    }

    [Given("^acme-payments n'a plus de propriétaire$")]
    public void NoOwner() => instance.Owner = ApiOwner.Common();

    [Given("^l'instance n'a pas encore lu les réponses du contrat$")]
    public void AnswersNotRead() => instance.Altered = served => served with { Answers = null };

    [Given("^l'instance est plus ancienne que la CLI et ne sert pas de réponses$")]
    public void AnswersNotServed() => instance.Altered = served => served with { Answers = null, ServesAnswers = false };

    [Given("^l'instance n'a pas encore lu les textes des champs$")]
    public void TextsNotRead() => instance.Altered = served => served with { AwaitsTexts = true };

    [When("^l'agent de Karim demande la description de « (.+) » d'« (.+) »$")]
    public async Task TheAgentAsks(string operation, string api)
    {
        try
        {
            described = await new DescribeOperationUseCase(instance).HandleAsync(new DescribeOperationQuery(new ApiName(api), new OperationId(operation)), TestContext.Current.CancellationToken);
        }
        catch (Exception refused) when (refused is OperationNotFoundException or ApiWithoutOwnerException)
        {
            refusal = refused;
        }
    }

    [Then(@"^il lit l'opération « (.+) » de la version (\S+), « (.+) », qui écrit$")]
    public void TheOperation(string key, string version, string description) =>
        Assert.Equal((key, version, description, true, true), (Described.Key.Value, Described.Version.Value, Described.Description, Described.Writes, Described.Callable));

    [Then("^il lit ces entrées, dans l'ordre du contrat :$")]
    public void TheInputs(Table expected) => Assert.Equal(
        expected.Rows.Select(row => string.Join(" | ", row["place"], row["champ"], row["argument"], row["type"], row["requis"], row["règle"], row["texte"])),
        Described.Inputs.Select(input => string.Join(" | ", input.Field.Place, input.Field.Name, Typed(input), input.Field.Type.Kind, input.Field.Required ? "oui" : "non", Rule(input.Field.Rules), input.Field.Meaning?.Description)));

    [Then("^il lit les sorties « (.+) »$")]
    public void TheOutputs(string outputs) => Assert.Equal(outputs, Told(Described.Outputs));

    [Then("^il lit les erreurs « (.+) »$")]
    public void TheErrors(string errors) => Assert.Equal(errors, Told(Described.Errors));

    [Then("^la liste des erreurs est vide$")]
    public void NoError() => Assert.Empty(Described.Errors!);

    [Then("^rien n'est signalé$")]
    public void NothingToTell() => Assert.Empty(Described.Notices);

    [Then("^ni les sorties ni les erreurs ne sont données$")]
    public void NoAnswer() => Assert.Equal((null, null), (Described.Outputs, Described.Errors));

    [Then(@"^il est signalé « (\w+) »$")]
    public void ItIsTold(DescriptionNotice notice) => Assert.Equal([notice], Described.Notices);

    [Then("^l'opération ne peut pas être appelée par la CLI$")]
    public void NotCallable() => Assert.False(Described.Callable);

    [Then("^sa demande est refusée : l'opération « (.+) » est inconnue$")]
    public void TheOperationIsUnknown(string operation) => Assert.Equal(operation, Assert.IsType<OperationNotFoundException>(refusal).Operation);

    [Then(@"^sa demande est refusée : « (\S+) » n'a pas de propriétaire$")]
    public void TheApiHasNoOwner(string api) => Assert.Equal(api, Assert.IsType<ApiWithoutOwnerException>(refusal).Api.Value);

    private string Typed(DescribedInputViewModel input) =>
        Described.Repeated.Any(argument => argument.Spot.Name == input.Field.Name) ? "par élément" : input.Typed ? "oui" : "non";

    private static string Told(IReadOnlyList<OperationAnswerViewModel>? answers) =>
        string.Join(", ", answers!.Select(answer => $"{answer.Status} ({string.Join(", ", answer.Fields.Select(field => field.Name))})"));

    private static string Rule(CatalogueFieldRules rules) => rules.Minimum is { } minimum ? $"de {minimum.Value} à {rules.Maximum!.Value}" : string.Join(", ", rules.Values);

    /// <summary>The Foundry instance: the page of each operation of the contract, as a pass kept it.</summary>
    private sealed class Instance(ApiIdentity api, CatalogueOperationDescription kept) : IOperationDescriptionsGateway
    {
        public ApiOwner Owner { get; set; } = ApiOwner.Common();

        public Func<ServedDescription, ServedDescription> Altered { get; set; } = served => served;

        public Task<ServedDescription> ServedAsync(ApiName name, OperationId operation, CancellationToken cancellationToken)
        {
            var found = kept.Operations.FirstOrDefault(candidate => candidate.Id == operation.Text) ?? throw new OperationNotFoundException(name, operation.Text);
            var signature = new OperationSignature(new OperationName(new OperationKey(found.Key), operation), new CallableFields(found.Fields.Select(Callable)));
            return Task.FromResult(Altered(new ServedDescription(api.Version, new CallableApi(Owner, null), signature, found.Fields)
            {
                Description = found.Description,
                Answers = OperationAnswerViewModel.Of(found, kept.Answers),
            }));
        }

        private static CallableField Callable(CatalogueField field) => new(
            new CallableSpot(Enum.Parse<CallPlace>(field.Place, ignoreCase: true), field.Name),
            new CallableRule(field.Required, new CallableType(new CallableKind(field.Type.Kind, field.Type.Items), new CallableValues([], new CallableRange(null, null)))));
    }
}
