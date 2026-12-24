// Bindings of operation-call.feature and of operation-answer.feature: the call of an operation of the catalogue on the mock of its API (FR-501, FR-502), at
// the use-case level. CallOperationUseCase reads the operation through a double of the instance, which serves the contracts
// of tests/Resources/reference/foundry-call read by the real reader of contracts, and sends it to a double of the mocks,
// which answers what a scenario gives it and counts what it receives. The page of the instance read over HTTP, the real
// Microcks, the line the command line prints and its exit codes are proven by Foundry.IntegrationTest (Cli/CallTests).
using System.Diagnostics.CodeAnalysis;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Reqnroll;

namespace Foundry.UnitTest.Catalogue;

[Binding]
[Scope(Tag = "operation-call")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class OperationCallSteps
{
    private readonly InstanceOfContracts instance = new();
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
                .HandleAsync(new CallOperationQuery(new ApiName(api), new OperationId(operation), InstanceOfContracts.Typed(typed)), TestContext.Current.CancellationToken);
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
