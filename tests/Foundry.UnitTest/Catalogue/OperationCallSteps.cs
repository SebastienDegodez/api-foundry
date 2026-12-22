// Bindings of operation-call.feature and of operation-answer.feature: the call of an operation of the catalogue on the mock of its API (FR-501, FR-502), at
// the use-case level. CallOperationUseCase reads the operation through a double of the instance, which serves the contracts
// of tests/Resources/reference/foundry-call read by the real reader of contracts, and sends it to a double of the mocks,
// which answers what a scenario gives it and counts what it receives. The page of the instance read over HTTP, the real
// Microcks, the line the command line prints and its exit codes are proven by Foundry.IntegrationTest (Cli/CallTests).
using System.Diagnostics.CodeAnalysis;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractCompatibility;
using Reqnroll;

namespace Foundry.UnitTest.Catalogue;

[Binding]
[Scope(Tag = "operation-call")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class OperationCallSteps
{
    private static readonly Uri Microcks = new("https://microcks.acme.internal");

    private readonly CatalogueInstance instance = new();
    private readonly Mocks mocks = new();
    private CalledOperationViewModel? answer;
    private Exception? refusal;

    [Given(@"^(\S+) v(\S+) de (\S+) dans la vue interne du catalogue, avec son mock$")]
    public void TheCatalogueHolds(string api, string version, string team) =>
        instance.Serve(ApiIdentity.Of(api, version), ApiOwner.Of([new TeamSpaceId(team)]));

    [Given(@"^acme-payments n'a plus de propriétaire$")]
    public void NoOwner() => instance.Serve(ApiIdentity.Of("acme-payments", "2.3.0"), ApiOwner.Common());

    [Given(@"^le mock d'(\S+) répond (\d+) « (.+) » à « (\S+) (\S+) » avec « (.+) »$")]
    public void TheMockAnswers(string api, int status, string body, string method, string path, string request) =>
        mocks.Answer(method + " " + instance.MockOf(api) + path + " " + request, new MockAnswer(status, "application/json", body));

    [Given(@"^le mock d'(\S+) répond (\d+) « (.+) » à « (\S+) (\S+) » sans corps$")]
    public void TheMockAnswersWithoutBody(string api, int status, string body, string method, string path) =>
        TheMockAnswers(api, status, body, method, path, string.Empty);

    [When(@"^Karim appelle « (.+) » « (.+) » avec « (.+) »$")]
    public async Task KarimCalls(string api, string operation, string typed)
    {
        try
        {
            answer = await new CallOperationUseCase(instance, new JsonCallBodies(), mocks)
                .HandleAsync(new CallOperationQuery(new ApiName(api), new OperationId(operation), Typed(typed)), TestContext.Current.CancellationToken);
        }
        catch (Exception refused) when (refused is OperationNotFoundException or ApiWithoutOwnerException or CallArgumentRefusedException)
        {
            refusal = refused;
        }
    }

    [Then(@"^il reçoit la réponse (\d+) « (.+) »$")]
    public void HeReceives(int status, string body)
    {
        Assert.Null(refusal);
        Assert.Equal((status, body), (answer!.Answer.Status, answer.Answer.Body));
    }

    [Then(@"^la réponse est un succès$")]
    public void TheAnswerIsASuccess() => Assert.Equal((CallOutcome.Success, null), (answer!.Outcome, answer.Error));

    [Then(@"^la réponse est une erreur déclarée par le contrat, de code « (.+) » et de message « (.+) »$")]
    public void TheAnswerIsADeclaredError(string code, string message) =>
        Assert.Equal((CallOutcome.DeclaredError, new CallErrorViewModel(code, message)), (answer!.Outcome, answer.Error));

    [Then(@"^la réponse est une erreur déclarée par le contrat, sans code ni message$")]
    public void TheDeclaredErrorNamesNothing() =>
        Assert.Equal((CallOutcome.DeclaredError, new CallErrorViewModel(null, null)), (answer!.Outcome, answer.Error));

    [Then(@"^la réponse n'est pas déclarée par le contrat$")]
    public void TheAnswerIsUndeclared() => Assert.Equal((CallOutcome.Undeclared, null), (answer!.Outcome, answer.Error));

    [Then(@"^l'appel est refusé : l'opération « (.+) » est inconnue$")]
    public void TheOperationIsUnknown(string operation) => Assert.Equal(operation, Assert.IsType<OperationNotFoundException>(refusal).Operation);

    [Then(@"^l'appel est refusé : « (\S+) » n'a pas de propriétaire$")]
    public void TheApiHasNoOwner(string api) => Assert.Equal(api, Assert.IsType<ApiWithoutOwnerException>(refusal).Api.Value);

    [Then(@"^l'appel est refusé : « (\S+) » est « (\w+) »$")]
    public void TheArgumentIsRefused(string argument, CallArgumentFlaw flaw)
    {
        var refused = Assert.IsType<CallArgumentRefusedException>(refusal);
        Assert.Equal((argument, flaw), (refused.Argument, refused.Flaw));
    }

    [Then(@"^le mock n'a rien reçu$")]
    public void NothingWasSent() => Assert.Equal((0, null), (mocks.Received, answer));

    /// <summary>The words typed after the operation: the values of the path, then each named field with its value.</summary>
    private static CallArguments Typed(string typed)
    {
        var words = typed.Split(' ');
        var named = Array.FindIndex(words, word => word.StartsWith("--", StringComparison.Ordinal));
        var values = named < 0 ? words : words[..named];
        return new CallArguments([.. values], [.. words[values.Length..].Chunk(2).Select(option => new CallOption(option[0][2..], option[1]))]);
    }

    /// <summary>The Foundry instance: the page of each operation of the contracts it serves, its owner and its mock.</summary>
    private sealed class CatalogueInstance : ICallableOperationsGateway
    {
        private readonly ContractOperationsDescriptions reader = new(new YamlContractDescriptions());
        private readonly Dictionary<string, (ApiIdentity Api, ApiOwner Owner)> served = [];

        public void Serve(ApiIdentity api, ApiOwner owner) => served[api.Name.Value] = (api, owner);

        public string MockOf(string api) => MockAddress.Of(Microcks, served[api].Api).Value;

        public async Task<ServedOperation> ServedAsync(ApiName api, OperationId operation, CancellationToken cancellationToken)
        {
            var (identity, owner) = served[api.Value];
            var file = Path.Combine(AppContext.BaseDirectory, "Catalogue", "reference", "foundry-call", identity.Name.Value + "-" + identity.Version.Value + ".yaml");
            var described = reader.Operations(await File.ReadAllTextAsync(file, cancellationToken))!.Operations.FirstOrDefault(candidate => candidate.Id == operation.Text)
                ?? throw new OperationNotFoundException(api, operation.Text);
            return new ServedOperation(
                new CallableApi(owner, MockAddress.Of(Microcks, identity)),
                new CallableOperation(new OperationName(new OperationKey(described.Key), operation), new CallableContract(new CallableFields(described.Fields.Select(Field)), new DeclaredStatuses([.. described.Responses]))));
        }

        private static CallableField Field(DescribedField field) => new(
            new CallableSpot(Enum.Parse<CallPlace>(field.Place, ignoreCase: true), field.Name),
            new CallableRule(field.Required, new CallableType(
                new CallableKind(field.Type.Kind, field.Type.Items),
                new CallableValues([.. field.Rules.Values], new CallableRange(Bound(field.Rules.Minimum), Bound(field.Rules.Maximum))))));

        private static CallableBound? Bound(DescribedBound? bound) => bound is null ? null : new(bound.Value, bound.Exclusive);
    }

    /// <summary>The mocks: each request answered by its verb, address and body; any other fails the scenario.</summary>
    private sealed class Mocks : IMicrocksMocksGateway
    {
        private readonly Dictionary<string, MockAnswer> answers = [];

        public int Received { get; private set; }

        public void Answer(string request, MockAnswer answer) => answers[request] = answer;

        public Task<MockAnswer> SendAsync(MockCall call, MockRequest request, CancellationToken cancellationToken)
        {
            Received++;
            return Task.FromResult(answers[request.Method + " " + call.Address.AbsoluteUri + " " + request.Body]);
        }
    }
}
