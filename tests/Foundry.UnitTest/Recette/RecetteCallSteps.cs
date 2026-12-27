using System.Diagnostics.CodeAnalysis;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.UnitTest.Catalogue;
using Reqnroll;

// Bindings of recette-call.feature and recette-write.feature (FR-506): the call of an operation on the recette of its API (FR-502, NFR-04), at the use-case level.
// The operation comes from a double of the instance, which serves the contracts of tests/Resources/reference/foundry-call read by
// the real reader; the recette is a double that keeps what it receives. The option, the environment variable, the outputs, TLS and
// the exit codes are proven by Foundry.IntegrationTest (Cli/RecetteCallTests).
namespace Foundry.UnitTest.Recette;

[Binding]
[Scope(Tag = "recette-call")]
[Scope(Tag = "recette-write")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class RecetteCallSteps
{
    private readonly InstanceOfContracts instance = new();
    private readonly Recettes recettes = new();
    private readonly Mock mock = new();
    private readonly SeenApis catalogue = new();
    private OfferedSecret secret = new(null);
    private CalledOperationViewModel? called;
    private Exception? refusal;

    [Given(@"^(\S+) v(\S+) de (\S+) dans la vue interne du catalogue, avec son mock et sa recette « (.+) »$")]
    public void TheCatalogueHolds(string api, string version, string team, string address)
    {
        instance.Serve(ApiIdentity.Of(api, version), ApiOwner.Of([new TeamSpaceId(team)]));
        recettes.Address = RecetteAddress.Of(address);
    }

    [Given(@"^le secret d'accès de Karim « (.+) »$")]
    public void TheSecretOfKarim(string written) => secret = new OfferedSecret(written);

    [Given(@"^Karim n'a pas de secret d'accès$")]
    public void NoSecret() => secret = new OfferedSecret(null);

    [Given(@"^le contrat déclare aussi « (\S+) » en « (.+) »$")]
    public void TheContractDeclaresToo(string operation, string key) => instance.Added = new CallableOperation(
        new OperationName(new OperationKey(key), new OperationId(operation)), new CallableContract(new CallableFields([]), new DeclaredStatuses(["200"])));

    [Given(@"^la recette répond (\d+) sans corps$")]
    public void NoBody(int status) => recettes.Answer = new MockAnswer(status, string.Empty, string.Empty);

    [Given(@"^le mock répond (\d+) « (.+) »$")]
    public void TheMockAnswers(int status, string body) => mock.Answer = new MockAnswer(status, "application/json", body);

    [Given(@"^la recette ne donne pas de réponse : « (\S+) »$")]
    public void NoAnswer(string failure) => recettes.Failure = Enum.Parse<RecetteFailure>(failure);

    [Given(@"^Karim interrompt la commande pendant que la recette traite l'appel$")]
    public void KarimInterrupts() => recettes.Interrupted = true;

    [Given(@"^le contrat déclare l'accès « (.+) »$")]
    public void TheContractDeclares(string accesses) =>
        instance.Accesses = DeclaredAccesses.Of(accesses == "aucun" ? [] : [.. accesses.Split(" ; ")]);

    [Given(@"^le catalogue n'a pas encore lu l'accès du contrat$")]
    public void NotReadYet() => instance.Accesses = DeclaredAccesses.Unknown;

    [Given(@"^payments-team n'a pas déclaré de recette$")]
    public void NoRecette() => recettes.Address = null;

    [Given(@"^acme-payments n'a plus de propriétaire, sa recette restant déclarée$")]
    public void NoOwner() => instance.Serve(ApiIdentity.Of("acme-payments", "2.3.0"), ApiOwner.Common());

    [Given(@"^la recette répond (\d+) « ([^«]+) »$")]
    public void TheRecetteAnswers(int status, string body) => recettes.Answer = new MockAnswer(status, "application/json", body);

    [Given(@"^la recette répond (\d+) « (.+) » de type « (.+) »$")]
    public void TheRecetteAnswers(int status, string body, string mediaType) => recettes.Answer = new MockAnswer(status, mediaType, body);

    [Given(@"^le catalogue que voit Karim tient aussi « (.+) »$")]
    public void TheCatalogueHoldsToo(string api) => catalogue.Names.Add(api);

    [When(@"^Karim appelle « ([^»]+) » en recette$")]
    public Task KarimCalls(string operation) => CallsTheRecette(operation, string.Empty, allowWrite: false);

    [When(@"^Karim appelle « ([^»]+) » en recette avec « ([^»]+) »$")]
    public Task KarimCalls(string operation, string typed) => CallsTheRecette(operation, typed, allowWrite: false);

    [When(@"^Karim appelle « ([^»]+) » en recette avec « ([^»]+) » et --allow-write$")]
    public Task KarimCallsAllowingToWrite(string operation, string typed) => CallsTheRecette(operation, typed, allowWrite: true);

    [When(@"^Karim appelle « (.+) » sans donner de cible, avec « (.+) »$")]
    public Task KarimCallsTheMock(string operation, string typed) => Calling(async token =>
        called = await new CallOperationUseCase(instance, new JsonCallBodies(), mock).HandleAsync(Call(operation, typed), token));

    private Task CallsTheRecette(string operation, string typed, bool allowWrite) => Calling(async token =>
        called = await new CallRecetteOperationUseCase(instance, recettes, catalogue, new JsonCallBodies(), recettes)
            .HandleAsync(new CallRecetteOperationQuery(Call(operation, typed), secret, allowWrite), token));

    private static CallOperationQuery Call(string operation, string typed) =>
        new(new ApiName("acme-payments"), new OperationId(operation), typed.Length == 0 ? new CallArguments([], []) : InstanceOfContracts.Typed(typed));

    private async Task Calling(Func<CancellationToken, Task> call)
    {
        try
        {
            await call(TestContext.Current.CancellationToken);
        }
        catch (Exception refused) when (refused is not NullReferenceException)
        {
            refusal = refused;
        }
    }

    [Then(@"^la recette a reçu « (\S+ \S+) » avec « (\S+): (.+) »$")]
    public void TheRecetteReceived(string line, string header, string value)
    {
        var (sent, headers, _) = Assert.Single(recettes.Received);
        Assert.Equal((line, value), (sent, headers[header]));
        Assert.Equal(1, headers.Values.Count(sentValue => sentValue.Contains("rct_9Xp2Lm7Q", StringComparison.Ordinal)));
    }

    [Then(@"^il reçoit de la recette (\d+) « (.+) », (un succès|une erreur déclarée)$")]
    public void HeReceives(int status, string body, string outcome)
    {
        Assert.Equal(new MockAnswerViewModel(status, "application/json", body), called!.Answer);
        Assert.Equal(outcome == "un succès" ? CallOutcome.Success : CallOutcome.DeclaredError, called.Outcome);
        Assert.Equal(outcome == "un succès" ? null : new CallErrorViewModel(null, null), called.Error);
        Assert.Empty(called.Notices);
    }

    [Then(@"^avec le corps « (.+) »$")]
    public void WithTheBody(string body)
    {
        var received = Assert.Single(recettes.Received);
        Assert.Equal((body, "application/json"), (received.Body, received.Headers["Content-Type"]));
    }

    [Then(@"^il reçoit de la recette (\d+) sans corps, un succès$")]
    public void HeReceivesNoBody(int status)
    {
        Assert.Equal((new MockAnswerViewModel(status, string.Empty, string.Empty), CallOutcome.Success), (called!.Answer, called.Outcome));
        Assert.Empty(called.Notices);
    }

    [Then(@"^il reçoit du mock (\d+) « (.+) »$")]
    public void HeReceivesFromTheMock(int status, string body) =>
        Assert.Equal((new MockAnswerViewModel(status, "application/json", body), 1), (called!.Answer, mock.Received));

    [Then(@"^la CLI peut dire que la recette a refusé l'accès$")]
    public void TheAccessIsRefused() => Assert.Equal([CallNotice.AccessRefused], called!.Notices);

    [Then(@"^il lit de la recette (\d+) « (.+) », et des valeurs sont dites non montrées$")]
    public void HeReadsTheRest(int status, string body)
    {
        Assert.Equal(new MockAnswerViewModel(status, "application/json", body), called!.Answer);
        Assert.Equal(CallNotice.ValuesWithheld, called.Notices[^1]);
    }

    [Then(@"^l'erreur de la recette se lit « (.+) » et « (.+) »$")]
    public void TheErrorReads(string code, string message) => Assert.Equal(new CallErrorViewModel(code, message), called!.Error);

    [Then(@"^il lit de la recette (\d+) « (.+) » de type « (.+) », et le type est dit non montré$")]
    public void HeReadsAllButTheType(int status, string body, string mediaType)
    {
        Assert.Equal(new MockAnswerViewModel(status, mediaType, body), called!.Answer);
        Assert.Equal([CallNotice.MediaTypeWithheld], called.Notices);
    }

    [Then(@"^la réponse (\d+) de la recette est dite sans son contenu : « (\S+) »$")]
    public void TheAnswerIsWithheld(int status, string notice)
    {
        Assert.Equal((new MockAnswerViewModel(status, "application/json", string.Empty), null), (called!.Answer, called.Error));
        Assert.Equal(Enum.Parse<CallNotice>(notice), called.Notices[^1]);
    }

    [Then(@"^le refus nomme « (.+) » et « (.+) », et la variable « (.+) »$")]
    public void TheRefusalNames(string api, string other, string variable)
    {
        var shared = Assert.IsType<RecetteSecretSharedException>(refusal);
        Assert.Equal((api, other, variable), (shared.Api.Value, Assert.Single(shared.Others).Value, shared.Variable.Name));
    }

    [Then(@"^l'appel en recette est refusé : « (\S+) »$")]
    public void TheCallIsRefused(string reason) => Assert.Equal((reason, null), (refusal?.Message, called));

    [Then(@"^l'appel en recette est refusé : « (\S+) », cause « (\S+) »$")]
    public void TheCallFailed(string reason, string failure)
    {
        TheCallIsRefused(reason);
        Assert.Equal(Enum.Parse<RecetteFailure>(failure), refusal is RecetteWriteUnconfirmedException unconfirmed ? unconfirmed.Failure : ((RecetteUnreachableException)refusal!).Failure);
    }

    [Then(@"^l'appel en recette s'arrête, sans autre refus$")]
    public void TheCallStops() => Assert.IsType<OperationCanceledException>(refusal);

    [Then(@"^la recette a été appelée une seule fois$")]
    public void CalledOnce() => Assert.Single(recettes.Received);

    [Then(@"^la recette n'a rien reçu$")]
    public void NothingWasSent() => Assert.Empty(recettes.Received);

    /// <summary>The catalogue as Karim sees it: acme-payments, and the APIs a scenario adds.</summary>
    private sealed class SeenApis : IDiscoverableApisGateway
    {
        public List<string> Names { get; } = ["acme-payments"];

        public Task<DiscoveredApisViewModel> ServedAsync(CatalogueScopeChoice scope, CancellationToken cancellationToken) =>
            Task.FromResult(new DiscoveredApisViewModel(null, scope == CatalogueScopeChoice.All ? [.. Names.Select(Api)] : []));

        private static DiscoveredApiViewModel Api(string name) =>
            new(ApiIdentity.Of(name, "1.0.0"), new CataloguedApi(ApiOwner.Common(), ApiProtocol.Rest), null, null, null);
    }

    /// <summary>The recette and its declared address: it keeps the line, the headers and the body of each request.</summary>
    private sealed class Recettes : IDeclaredRecettesGateway, IRecettesGateway
    {
        public RecetteAddress? Address { get; set; }

        public MockAnswer? Answer { get; set; }

        public RecetteFailure? Failure { get; set; }

        /// <summary>Whether the person stops the command while the recette holds the request.</summary>
        public bool Interrupted { get; set; }

        public List<(string Line, IReadOnlyDictionary<string, string> Headers, string Body)> Received { get; } = [];

        public Task<RecetteAddress?> AddressOfAsync(ApiName api, CancellationToken cancellationToken) => Task.FromResult(Address);

        public Task<MockAnswer> SendAsync(RecetteCall call, MockRequest request, CancellationToken cancellationToken)
        {
            Received.Add((request.Method + " " + call.Address.AbsoluteUri, request.Headers, request.Body));
            return Interrupted ? throw new OperationCanceledException() : Failure is { } failure ? throw new RecetteUnreachableException(failure) : Task.FromResult(Answer!);
        }
    }

    /// <summary>The mock of the API: it counts what it receives.</summary>
    private sealed class Mock : IMicrocksMocksGateway
    {
        public MockAnswer? Answer { get; set; }

        public int Received { get; private set; }

        public Task<MockAnswer> SendAsync(MockCall call, MockRequest request, CancellationToken cancellationToken)
        {
            Received++;
            return Task.FromResult(Answer!);
        }
    }
}
