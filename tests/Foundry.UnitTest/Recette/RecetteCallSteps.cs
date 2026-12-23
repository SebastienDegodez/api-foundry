using System.Diagnostics.CodeAnalysis;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.UnitTest.Catalogue;
using Reqnroll;

// Bindings of recette-call.feature: the call of an operation on the recette of its API (FR-502, NFR-04), at the use-case level.
// The operation comes from a double of the instance, which serves the contracts of tests/Resources/reference/foundry-call read by
// the real reader; the recette is a double that keeps what it receives. The option, the environment variable, the outputs, TLS and
// the exit codes are proven by Foundry.IntegrationTest (Cli/RecetteCallTests).
namespace Foundry.UnitTest.Recette;

[Binding]
[Scope(Tag = "recette-call")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class RecetteCallSteps
{
    private readonly InstanceOfContracts instance = new();
    private readonly Recettes recettes = new();
    private RecetteSecret? secret;
    private CalledOperationViewModel? called;
    private Exception? refusal;

    [Given(@"^(\S+) v(\S+) de (\S+) dans la vue interne du catalogue, avec son mock et sa recette « (.+) »$")]
    public void TheCatalogueHolds(string api, string version, string team, string address)
    {
        instance.Serve(ApiIdentity.Of(api, version), ApiOwner.Of([new TeamSpaceId(team)]));
        recettes.Address = RecetteAddress.Of(address);
    }

    [Given(@"^le secret d'accès de Karim « (.+) »$")]
    public void TheSecretOfKarim(string written) => secret = RecetteSecret.Of(written);

    [Given(@"^le contrat déclare l'accès « (.+) »$")]
    public void TheContractDeclares(string accesses) =>
        instance.Accesses = DeclaredAccesses.Of(accesses == "aucun" ? [] : [.. accesses.Split(" ; ")]);

    [Given(@"^le catalogue n'a pas encore lu l'accès du contrat$")]
    public void NotReadYet() => instance.Accesses = DeclaredAccesses.Unknown;

    [Given(@"^payments-team n'a pas déclaré de recette$")]
    public void NoRecette() => recettes.Address = null;

    [Given(@"^acme-payments n'a plus de propriétaire, sa recette restant déclarée$")]
    public void NoOwner() => instance.Serve(ApiIdentity.Of("acme-payments", "2.3.0"), ApiOwner.Common());

    [Given(@"^la recette répond (\d+) « (.+) »$")]
    public void TheRecetteAnswers(int status, string body) => recettes.Answer = new MockAnswer(status, "application/json", body);

    [When(@"^Karim appelle « (.+) » en recette avec « (.+) »$")]
    public async Task KarimCalls(string operation, string typed)
    {
        try
        {
            var call = new CallOperationQuery(new ApiName("acme-payments"), new OperationId(operation), InstanceOfContracts.Typed(typed));
            called = await new CallRecetteOperationUseCase(instance, recettes, new JsonCallBodies(), recettes)
                .HandleAsync(new CallRecetteOperationQuery(call, secret!), TestContext.Current.CancellationToken);
        }
        catch (Exception refused) when (refused is not NullReferenceException)
        {
            refusal = refused;
        }
    }

    [Then(@"^la recette a reçu « (\S+ \S+) » avec « (\S+): (.+) »$")]
    public void TheRecetteReceived(string line, string header, string value)
    {
        var (sent, headers) = Assert.Single(recettes.Received);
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

    [Then(@"^la CLI peut dire que la recette a refusé l'accès$")]
    public void TheAccessIsRefused() => Assert.Equal([CallNotice.AccessRefused], called!.Notices);

    [Then(@"^la réponse (\d+) de la recette est dite sans son contenu$")]
    public void TheAnswerIsWithheld(int status)
    {
        Assert.Equal((new MockAnswerViewModel(status, string.Empty, string.Empty), null), (called!.Answer, called.Error));
        Assert.Equal(CallNotice.AnswerWithheld, called.Notices[^1]);
    }

    [Then(@"^l'appel en recette est refusé : « (\S+) »$")]
    public void TheCallIsRefused(string reason) => Assert.Equal((reason, null), (refusal?.Message, called));

    [Then(@"^la recette n'a rien reçu$")]
    public void NothingWasSent() => Assert.Empty(recettes.Received);

    /// <summary>The recette and its declared address: it keeps the line and the headers of each request.</summary>
    private sealed class Recettes : IDeclaredRecettesGateway, IRecettesGateway
    {
        public RecetteAddress? Address { get; set; }

        public MockAnswer? Answer { get; set; }

        public List<(string Line, IReadOnlyDictionary<string, string> Headers)> Received { get; } = [];

        public Task<RecetteAddress?> AddressOfAsync(ApiName api, CancellationToken cancellationToken) => Task.FromResult(Address);

        public Task<MockAnswer> SendAsync(RecetteCall call, MockRequest request, CancellationToken cancellationToken)
        {
            Received.Add((request.Method + " " + call.Address.AbsoluteUri, request.Headers));
            return Task.FromResult(Answer!);
        }
    }
}
