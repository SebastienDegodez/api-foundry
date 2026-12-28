using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Foundry.Application.Catalogue;
using Foundry.Application.Design;
using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Microcks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Reqnroll;

// Bindings of microcks-as-the-person.feature (PRD-access A1.5): the gateway as the module composes it, over HTTP, against a stand-in for
// Microcks and for the token endpoint of its realm.
namespace Foundry.UnitTest.MicrocksAsThePerson;

[Binding]
[Scope(Tag = "microcks-as-the-person")]
public sealed class MicrocksAsThePersonSteps : IDisposable
{
    private const string Assertion = "attestation+de/Claire";

    private readonly HttpListener listener = new();
    private readonly ConcurrentQueue<string> received = new();
    private readonly string address;
    private string tokenUrl;
    private string? person;
    private int microcksAnswers = 200;
    private int realmAnswers = 200;
    private string? tokenRequest;
    private string tokenAnswer = """{"access_token":"jeton-du-realm","expires_in":300}""";
    private string result = string.Empty;

    public MicrocksAsThePersonSteps()
    {
        using var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        address = $"http://127.0.0.1:{((IPEndPoint)probe.LocalEndpoint).Port}/";
        probe.Stop();
        tokenUrl = address + "token";
        listener.Prefixes.Add(address);
        listener.Start();
        _ = Task.Run(ServeAsync);
    }

    [Given("^un Microcks protégé, que Foundry lit avec son compte de service$")]
    public static void Protected()
    {
        // The stand-in is started by the constructor.
    }

    [Given("^Claire, qui a un jeton pour Microcks$")]
    public void HasAToken() => person = "jeton-de-claire";

    [Given("^une lecture que personne ne demande, ou dont la personne n'a pas de jeton pour Microcks$")]
    public void HasNone() => person = null;

    [Given("^un Microcks sans adresse de jeton réglée$")]
    public void WithoutSignIn() => tokenUrl = string.Empty;

    [Given(@"^un Microcks qui répond (\d+)$")]
    public void MicrocksAnswers(int status) => microcksAnswers = status;

    [Given(@"^un realm de Microcks qui répond (\d+)$")]
    public void RealmAnswers(int status) => realmAnswers = status;

    [Given("^un realm de Microcks qui répond 200 sans jeton$")]
    public void RealmGivesNoToken() => tokenAnswer = "{}";

    [When("^elle liste les API importées$")]
    public Task Lists() => ReadAsync(provider => ShownBy(provider).ImportedApisAsync(CancellationToken.None).AsTask());

    [When("^elle télécharge le contrat d'une API du catalogue$")]
    public Task Downloads() => ReadAsync(provider => provider.GetRequiredService<IApiContractTextsGateway>().TextOfAsync(ApiIdentity.Of("Claims", "1.0"), CancellationToken.None).AsTask());

    [When("^Foundry cherche à qui est l'API que Claire veut changer$")]
    public Task LooksForTheOwner() => ReadAsync(provider => ContractsWithoutDeleted.WholeOf(ShownBy(provider)).ImportedApisAsync(CancellationToken.None).AsTask());

    [When("^Foundry lui présente l'attestation de Claire$")]
    public async Task Redeems()
    {
        try
        {
            var (token, lifetime) = await MicrocksPersonModule.RedeemAsync(Settings(), Assertion, CancellationToken.None);
            Assert.Equal("jeton-du-realm", token);
            Assert.Equal("Basic " + Convert.ToBase64String("foundry-reader:"u8) + " grant_type=urn%3Aietf%3Aparams%3Aoauth%3Agrant-type%3Ajwt-bearer&assertion=attestation%2Bde%2FClaire", tokenRequest);
            result = $"jeton pour {lifetime.TotalSeconds} s";
        }
        catch (Exception refused) when (refused is not Xunit.Sdk.XunitException)
        {
            result = refused.Message;
        }
    }

    [Then("^Microcks n'a reçu que le jeton de Claire$")]
    public void OnlyClaire() => Assert.Equal(["Bearer jeton-de-claire"], received.Distinct());

    [Then("^Microcks n'a reçu que le jeton du compte de service$")]
    public void OnlyTheServiceAccount() => Assert.Equal(["Bearer jeton-du-realm"], received.Distinct());

    [Then("^Microcks n'a reçu aucun jeton$")]
    public void NoToken() => Assert.Equal([string.Empty], received.Distinct());

    [Then(@"^la lecture est refusée : (\w+)$")]
    public void Refused(string reason) => Assert.Equal(reason, result);

    [Then("^l'échange donne « (.+) »$")]
    public void Gives(string expected) => Assert.Equal(expected, result);

    public void Dispose() => listener.Close();

    private static IMicrocksContractsGateway ShownBy(IServiceProvider provider) => provider.GetRequiredService<IMicrocksContractsGateway>();

    private async Task ReadAsync(Func<IServiceProvider, Task> read)
    {
        var configuration = Settings();
        var services = new ServiceCollection().AddSingleton<IDeletedApis>(new NothingDeleted()).AddMicrocksReadAsThePerson((_, _) => Task.FromResult(person));
        services.AddDesignModule(configuration);
        services.AddCatalogueModule(configuration);
        await using var provider = services.BuildServiceProvider();
        try
        {
            await read(provider);
        }
        catch (Exception refused)
        {
            result = refused.Message;
        }
    }

    private IConfigurationRoot Settings() => new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["foundry:microcks:url"] = address,
        ["foundry:microcks:token-url"] = tokenUrl,
        ["foundry:microcks:timeout"] = "10s",
    }).Build();

    private async Task ServeAsync()
    {
        while (listener.IsListening)
        {
            try
            {
                await AnswerAsync(await listener.GetContextAsync());
            }
            catch (Exception closed) when (closed is HttpListenerException or ObjectDisposedException or InvalidOperationException)
            {
                return;
            }
        }
    }

    private async Task AnswerAsync(HttpListenerContext context)
    {
        var isToken = context.Request.Url!.AbsolutePath == "/token";
        var authorization = context.Request.Headers["Authorization"] ?? string.Empty;
        if (isToken)
        {
            using var body = new StreamReader(context.Request.InputStream, Encoding.UTF8);
            tokenRequest = authorization + " " + await body.ReadToEndAsync();
        }
        else
        {
            received.Enqueue(authorization);
        }

        context.Response.StatusCode = isToken ? realmAnswers : microcksAnswers;
        await context.Response.OutputStream.WriteAsync(Encoding.UTF8.GetBytes(isToken ? tokenAnswer : "[]"));
        context.Response.Close();
    }

    private sealed class NothingDeleted : IDeletedApis
    {
        public Task<IReadOnlySet<ApiName>> DeletedAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlySet<ApiName>>(new HashSet<ApiName>());
    }
}
