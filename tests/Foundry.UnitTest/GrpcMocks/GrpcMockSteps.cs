// Bindings of grpc-mock.feature, at the use-case level: the answer of Microcks for a gRPC service, written as a real one (1.16.0) writes it, is
// read by its own reader with the contract protoc compiled, kept by the real store of files at the pass of the catalogue
// (ProjectApiOperationsUseCase), then read by Karim (ReadGrpcMethodUseCase); the views of the partners and of the public are written by their
// own passes, in the same directory.
using System.Diagnostics;
using Acme.Refunds.V2;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.Microcks;
using Foundry.Toolkit.JsonTrees;
using Foundry.Toolkit.Messages;
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;
using Foundry.UnitTest.GrpcMethods;
using Foundry.UnitTest.PartnerChanges;
using Foundry.UnitTest.Visibility;
using Microsoft.Extensions.Configuration;
using Reqnroll;

namespace Foundry.UnitTest.GrpcMocks;

[Binding]
[Scope(Tag = "grpc-mock")]
public sealed class GrpcMockSteps : IDisposable, IKeptCatalogueGateway, IMicrocksGrpcGateway
{
    private const string Service = "acme.refunds.v2.RefundService";
    private const string Find = "FindRefund";
    private const string Done = """{"refund_id":"REF-1"}""";

    private static readonly ApiIdentity Refunds = ApiIdentity.Of(Service, "v2");
    private static readonly TeamSpaceId Team = new("payments-team");
    private static readonly PartnerCompany LumenBank = new(new PartnerCompanyId("lumen-bank"), "Lumen Bank");
    private static readonly SignedInUser Karim = SignedInUser.MemberOf("checkout-team");
    private static readonly Uri Console = new("https://mocks.acme.test");

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-grpc-mock-").FullName;
    private readonly PassTime clock = new() { Now = new DateTimeOffset(2026, 12, 30, 9, 0, 0, TimeSpan.Zero) };
    private readonly PartnersOf companies = new(LumenBank);
    private readonly List<DeliveredApiExample> reviewed = [];
    private readonly FileApiOperationsStore operations;
    private readonly FileVisibilityJournal visibilities;
    private readonly TextsWithGrpc texts;

    /// <summary>The methods as the import of Microcks dispatches them: by the fields of a message that holds simple values alone.</summary>
    private readonly HeldGrpc held = new HeldGrpc()
        .Dispatch("CreateRefund", null, null)
        .Dispatch(Find, "QUERY_ARGS", "id && page")
        .Dispatch("SearchRefunds", "QUERY_ARGS", "payment_id")
        .Dispatch("WatchRefunds", "QUERY_ARGS", "id && page")
        .Dispatch("CancelRefund", "QUERY_ARGS", "id && page");

    private string? address;
    private string descriptor = ProtoFiles.InBase64(ProtoFiles.Compiled(RefundsReflection.Descriptor));
    private bool stopped;
    private bool beforeTheExamples;
    private GrpcMethodViewModel? opened;
    private Exception? refusal;

    public GrpcMockSteps()
    {
        operations = new FileApiOperationsStore(directory);
        visibilities = new FileVisibilityJournal(directory);
        texts = new TextsWithGrpc(
            new PublishedContractTexts(new ImportedContractTextsOfDesign(new CatalogueSources()), new ContractOperationsDescriptions(new YamlContractDescriptions()), NoEventOperations.Instance),
            new GrpcOfDesign(this),
            new ContractGrpcDescriptions(new GrpcDescriptions()));
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private GrpcMethodViewModel Page => refusal is null ? opened! : throw refusal;

    private GrpcMockViewModel Mock => Page.Mock ?? throw new InvalidOperationException("The mock of the method is not known.");

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Given(@"^acme\.refunds\.v2\.RefundService v2, service gRPC de payments-team$")]
    public static void TheService() => Assert.Equal(Service, RefundsReflection.Descriptor.Services[0].FullName);

    [Given("^l'administrateur a donné l'adresse gRPC de Microcks « (.+) »$")]
    public void TheAddress(string given) => address = given;

    [Given("^l'administrateur n'a pas donné l'adresse gRPC de Microcks$")]
    public void NoAddress() => address = null;

    [Given("^Microcks tient pour « (.+) » les exemples :$")]
    public void TheExamples(string method, Table examples)
    {
        held.Forget(method);
        foreach (var row in examples.Rows)
        {
            held.Hold(method, row["exemple"], row["demande"], row["réponse"]);
        }
    }

    [Given("^Inès a relu « (.+) » de « (.+) » dans Foundry$")]
    public void Reviewed(string example, string method) => reviewed.Add(new DeliveredApiExample(
        new ExampleOfOperation(new OperationKey(method), example),
        new ExampleTrace(new ExampleMaking(new ExampleAnswer("boundary-values", null), new ValueList<string>([])), new ExampleProof(new ExampleEndorsement(new ExampleReviewer("Inès", clock.Now), clock.Now), null))));

    [Given("^la réponse de « (.+) » de « FindRefund » a le statut (\\d+) dans Microcks$")]
    public void WithStatus(string example, string status)
    {
        held.Forget(Find);
        held.Hold(Find, example, """{"id":"REF-9"}""", Done, status);
    }

    [Given("^l'équipe a écrit dans Microcks la règle de réponse de « (.+) »$")]
    public void ByARule(string method) => held.Dispatch(method, "SCRIPT", "return 'terminé'");

    [Given("^la réponse de « (.+) » porte une valeur que Microcks calcule$")]
    public void AComputedValue(string example)
    {
        held.Forget(Find);
        held.Hold(Find, example, """{"id":"REF-1"}""", """{"refund_id":"{{ uuid() }}"}""");
    }

    [Given("^Microcks tient pour le service un contrat illisible$")]
    public void AnUnreadableContract() => descriptor = "bm9uZQ==";

    [Given("^une passe faite avant que Foundry garde les exemples gRPC$")]
    public void APassBefore() => beforeTheExamples = true;

    [Given("^Microcks tient pour « FindRefund » (\\d+) exemples$")]
    public void Many(int count)
    {
        held.Forget(Find);
        for (var number = 1; number <= count; number++)
        {
            HoldSized("exemple " + number, 1);
        }
    }

    [Given("^Microcks tient pour « FindRefund » un exemple de (\\d+) caractères, puis 1 petit$")]
    public void AHugeOne(int characters)
    {
        held.Forget(Find);
        HoldSized("géant", characters);
        HoldSized("petit", 1);
    }

    [Given("^une passe a gardé les exemples, puis Microcks s'est arrêté$")]
    public async Task ThenStopped()
    {
        await PassAsync();
        stopped = true;
    }

    [Given("^le service est privé à payments-team$")]
    public Task Private() => ShownAsync(ApiVisibility.Private);

    [Given("^le service est public, et ouvert à Lumen Bank$")]
    public async Task OpenToTheOutside()
    {
        await ShownAsync(ApiVisibility.Public);
        await new DecidePartnerOpeningUseCase(this, companies, new FilePartnerDecisionJournal(directory), clock, SignedInUser.ManagerOf(Team.Value)).HandleAsync(
            new DecidePartnerOpeningCommand(new PartnerDecisionId(Guid.NewGuid()), new PartnerMove(new PartnerOpening(Refunds.Name, LumenBank.Id), PartnerDecisionKind.Opening), new PartnerDecider("Inès")), Stop);
    }

    [When("^Karim ouvre la méthode « (\\w+) »$")]
    public Task KarimOpens(string method) => OpenAsync(method, Karim);

    [When("^Karim ouvre la méthode « (.+) », dont Microcks tient un exemple$")]
    public Task KarimOpensOneWithAnExample(string method)
    {
        held.Hold(method, "par paiement", """{"payment_id":"PAY-1"}""", Done);
        return OpenAsync(method, Karim);
    }

    [When("^Léa, de Lumen Bank, ouvre la méthode « (.+) »$")]
    public Task LeaOpens(string method) => OpenAsync(method, PartnerUser.Of(LumenBank.Id.Value));

    [When("^Foundry démarre$")]
    public void FoundryStarts() => refusal = Record.Exception(Address);

    [Then("^il s'arrête en nommant « (.+) », sans répéter l'adresse$")]
    public void ItStops(string setting)
    {
        var message = Assert.IsType<InvalidOperationException>(refusal).Message;
        Assert.StartsWith(setting + " ", message, StringComparison.Ordinal);
        Assert.DoesNotContain("acme", message, StringComparison.Ordinal);
    }

    [Then("^il lit les exemples :$")]
    public void HeReads(Table expected) => Assert.Equal(
        expected.Rows.Select(row => (row["exemple"], row["demande"], row["réponse"], row["relu"])),
        Mock.Examples.Select(example => (example.Name, example.Request, example.Response, example.Reviewed ? "oui" : "non")));

    [Then("^la page dit que le mock choisit d'après « (.+) »$")]
    public void ByFields(string fields) => Assert.Equal((GrpcDispatch.Fields, fields), (Mock.Dispatch, string.Join(", ", Mock.Compared)));

    [Then("^la page dit que le mock rend toujours le même exemple$")]
    public void AlwaysTheSame()
    {
        Assert.Equal(GrpcDispatch.Same, Mock.Dispatch);
        Assert.Empty(Mock.Compared);
    }

    [Then("^le mock rend « (.+) » à sa demande$")]
    public void GivenToItsMessage(string example) => Assert.Equal((GrpcAnswered.Itself, null), (Example(example).Answered, Example(example).Given));

    [Then("^il copie de « (.+) » la commande :$")]
    public void TheCommand(string example, string command) => Assert.Equal(command.ReplaceLineEndings("\n"), Example(example).Command);

    [Then("^l'appel à copier est :$")]
    public void TheCall(string command) => Assert.Equal(command.ReplaceLineEndings("\n"), Page.Detail!.Call!.Command);

    [Then("^la page donne l'adresse « (.+) », (en|sans) TLS$")]
    public void AtThisAddress(string expected, string tls) => Assert.Equal(new GrpcMockAddressViewModel(expected, tls == "en"), Page.MockAddress);

    [Then("^la page dit que l'adresse n'est pas connue, et nomme le réglage « (.+) »$")]
    public void NoAddressIsKnown(string setting)
    {
        Assert.Null(Page.MockAddress);
        Assert.All([Language.French, Language.English], language => Assert.Contains(setting, MessageBundle.For(language).Text("ui.grpc.address.unknown"), StringComparison.Ordinal));
        Assert.Equal(setting, GrpcMockSettings.Address.Replace('.', '_').Replace('-', '_').ToUpperInvariant());
    }

    /// <summary>The shell itself reads the command, where a grpcurl of the test only writes each word it was given: a text that left its quotes would print a word more.</summary>
    [Then("^la commande de « (.+) », lue par un shell, n'est qu'un grpcurl avec la même demande$")]
    public async Task OnlyAGrpcurl(string example)
    {
        var start = new ProcessStartInfo("/bin/sh") { RedirectStandardOutput = true, RedirectStandardError = true };
        start.ArgumentList.Add("-c");
        start.ArgumentList.Add("grpcurl() { for word in \"$@\"; do printf '%s\\036' \"$word\"; done; }\n" + Example(example).Command);
        using var shell = Process.Start(start)!;
        var said = await shell.StandardOutput.ReadToEndAsync(Stop);
        Assert.Empty(await shell.StandardError.ReadToEndAsync(Stop));
        await shell.WaitForExitAsync(Stop);
        Assert.Equal(["-plaintext", "-d", Example(example).Request, "mocks.acme.test:9090", Service + "/FindRefund", ""], said.Split('\u001e'));
    }

    [Then("^la page dit que le mock rend « (.+) » à la demande de « (.+) »$")]
    public void GivesAnother(string given, string example) => Assert.Equal((GrpcAnswered.Another, given), (Example(example).Answered, Example(example).Given));

    [Then("^elle ne donne aucune commande pour « (.+) »$")]
    public void NoCommand(string example) => Assert.Null(Example(example).Command);

    [Then("^la page dit que (aucun client ne peut envoyer la demande|le mock échoue à donner la réponse) de « (.+) »$")]
    public void OutOfTheContract(string what, string example) => Assert.Equal(
        (what.StartsWith("aucun", StringComparison.Ordinal) ? GrpcAnswered.Unsent : GrpcAnswered.Failed, null), (Example(example).Answered, Example(example).Given));

    [Then("^la réponse de « (.+) » est (sans erreur|l'erreur \\w+)$")]
    public void ItsError(string example, string error) => Assert.Equal(error == "sans erreur" ? null : error["l'erreur ".Length..], Example(example).Error);

    [Then("^la page dit que Foundry ne sait pas ce que le mock rend à la demande de « (.+) »$")]
    public void NotKnown(string example) => Assert.Equal((GrpcAnswered.Untold, null), (Example(example).Answered, Example(example).Given));

    [Then("^il peut copier la commande de « (.+) »$")]
    public void ACommand(string example) => Assert.StartsWith("grpcurl -plaintext ", Example(example).Command, StringComparison.Ordinal);

    [Then("^la page dit que le contrat est illisible$")]
    public void Unreadable() => Assert.Equal((GrpcReading.Unreadable, null), (Page.Reading, Page.Detail));

    [Then("^les (\\d+) exemples restent lisibles$")]
    public void StillReadable(int count) => Assert.Equal((count, "terminé"), (Mock.Examples.Count, Mock.Examples[0].Name));

    [Then("^la page dit que le mock n'a rien à répondre$")]
    public void NothingToAnswer()
    {
        Assert.Empty(Mock.Examples);
        Assert.Equal(0, Mock.LeftOut);
    }

    [Then("^l'appel à copier n'a pas de commande$")]
    public void TheCallHasNoCommand()
    {
        Assert.NotEmpty(Page.Detail!.Call!.Message);
        Assert.Null(Page.Detail.Call.Command);
    }

    [Then("^depuis « (.+) », « Ouvrir dans Microcks » mène à « (.+) »$")]
    public void OpenedInMicrocks(string example, string url) => Assert.Equal(url, Example(example).MicrocksUrl);

    [Then("^la page montre la méthode, et dit que la prochaine passe lira ses exemples$")]
    public void Awaited()
    {
        Assert.Equal(GrpcReading.Read, Page.Reading);
        Assert.Null(Page.Mock);
        Assert.NotNull(Page.Detail!.Call!.Command);
    }

    [Then("^il lit (\\d+) exemples, et que (\\d+) autres ne sont pas montrés$")]
    public void SomeLeftOut(int shown, int leftOut) => Assert.Equal((shown, leftOut), (Mock.Examples.Count, Mock.LeftOut));

    [Then("^elle est refusée$")]
    public void Refused() => Assert.IsType<NotAnInternalUserException>(refusal);

    [Then("^il lit que l'API est inconnue$")]
    public void Unknown() => Assert.IsType<ApiNotInCatalogueException>(refusal);

    [Then("^ni la page de Léa ni la page publique ne disent un exemple$")]
    public async Task NothingOutside()
    {
        var (journal, before) = (new FilePartnerDecisionJournal(directory), Files());
        var (partners, open) = (new FilePartnerCatalogueStore(directory), new FilePublicCatalogueStore(directory));
        await new ProjectPartnerCataloguesUseCase(this, PartnerContentOf.Of(operations), journal, companies, partners).HandleAsync(new ProjectPartnerCataloguesCommand(PassId.New()), Stop);
        await new ProjectPublicCatalogueUseCase(this, PublicContentOf.Of(operations), visibilities, journal, open).HandleAsync(new ProjectPublicCatalogueCommand(PassId.New()), Stop);

        var views = string.Join('\n', Files().Except(before).Select(File.ReadAllText));
        Assert.Contains(Find, views, StringComparison.Ordinal);
        Assert.All(["terminé", "termin\\u00e9", "REF-1", "PAY-1", "9090"], secret => Assert.DoesNotContain(secret, views, StringComparison.OrdinalIgnoreCase));
    }

    Task<InternalCatalogue?> IKeptCatalogueGateway.ReadAsync(CancellationToken cancellationToken) => Task.FromResult<InternalCatalogue?>(Catalogue());

    Task<PrivateApis> IKeptCatalogueGateway.PrivateApisAsync(CancellationToken cancellationToken) => visibilities.PrivateApisAsync(cancellationToken);

    ValueTask<PublishedGrpcService?> IMicrocksGrpcGateway.GrpcServiceOfAsync(ApiIdentity api, CancellationToken cancellationToken) => stopped
        ? throw new MicrocksUnavailableException()
        : ValueTask.FromResult<PublishedGrpcService?>(new(held.Methods()) { Descriptor = descriptor });

    ValueTask<IReadOnlyList<GrpcMethodMock>?> IMicrocksGrpcGateway.GrpcMocksOfAsync(ApiIdentity api, string? contract, CancellationToken cancellationToken) =>
        ValueTask.FromResult(beforeTheExamples ? null : MicrocksGrpcMocks.Of(JsonTree.Read(held.Json()), api.Name.Value, contract));

    private GrpcMockAddress? Address() => GrpcMockSettings.AddressOf(
        new ConfigurationBuilder().AddInMemoryCollection([KeyValuePair.Create(GrpcMockSettings.Address.Replace('.', ':'), address)]).Build());

    private void HoldSized(string name, int characters) => held.Hold(Find, name, "{\"id\":\"" + name + "\"}", "{\"refund_id\":\"" + new string('x', characters) + "\"}");

    private GrpcExampleViewModel Example(string name) => Mock.Examples.Single(example => example.Name == name);

    private InternalCatalogue Catalogue() => InternalCatalogue.Of(
        CatalogueEntries.MostRecentOf([new CatalogueEntry(new ServedApi(Refunds, new ApiProtocol("GRPC")), new ApiImport(ApiOwner.Of([Team]), new ImportDate(clock.Now))).ExaminedAs(ApiExamples.Of(reviewed))]),
        new CataloguePass(new CatalogueTimeline(clock.Now, VersionsInForce.Of([Refunds], [])), ProposedVersions.Of(VersionComparisons.None)));

    private Task ShownAsync(ApiVisibility visibility) => visibilities.RecordAsync(Refunds.Name, new VisibilityDecisionId(Guid.NewGuid()), new VisibilityDecision(
        new VisibilityChange(ApiVisibility.Internal, visibility), new VisibilityTrace(new VisibilityDecider("Claire", Team), clock.Now)), Stop);

    private async Task PassAsync()
    {
        var sources = new CatalogueSources();
        await sources.WriteAsync(Catalogue(), Stop);
        await new ProjectApiOperationsUseCase(sources, texts, operations, sources, NoExampleRequests.Instance).HandleAsync(new ProjectApiOperationsCommand(PassId.New()), Stop);
    }

    private async Task OpenAsync(string method, IUserAuthorization person)
    {
        await PassAsync();
        refusal = await Record.ExceptionAsync(async () => opened = await new ReadGrpcMethodUseCase(this, operations, operations, new MicrocksAddresses(Console, Address()), person)
            .HandleAsync(new ReadGrpcMethodQuery(Refunds.Name, method), Stop));
    }

    private string[] Files() => Directory.GetFiles(directory, "*", SearchOption.AllDirectories);
}
