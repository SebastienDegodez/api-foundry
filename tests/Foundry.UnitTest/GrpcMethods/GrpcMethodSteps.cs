// Bindings of grpc-method.feature, at the use-case level: the contract Microcks holds of a gRPC service is described by Contract governance and
// kept by the real store of files at the pass of the catalogue (ProjectApiOperationsUseCase), then read by Karim (ReadCatalogueUseCase,
// ListGrpcMethodsUseCase, ReadGrpcMethodUseCase, ReadApiOperationUseCase, DownloadContractUseCase); the views of the partners and of the
// public are written by their own passes, in the same directory.
using System.Diagnostics;
using System.Text.Json.Nodes;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.Microcks;
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;
using Foundry.UnitTest.PartnerChanges;
using Foundry.UnitTest.Visibility;
using Google.Protobuf.Reflection;
using Reqnroll;

namespace Foundry.UnitTest.GrpcMethods;

[Binding]
[Scope(Tag = "grpc-method")]
public sealed class GrpcMethodSteps : IDisposable, IKeptCatalogueGateway, IMicrocksGrpcGateway
{
    private const string Service = "acme.payments.v1.RefundService";

    private static readonly ApiIdentity Refunds = ApiIdentity.Of(Service, "v1");
    private static readonly TeamSpaceId Team = new("payments-team");
    private static readonly PartnerCompany LumenBank = new(new PartnerCompanyId("lumen-bank"), "Lumen Bank");
    private static readonly SignedInUser Karim = SignedInUser.MemberOf("checkout-team");
    private static readonly Uri Mocks = new("https://mocks.acme.test");

    private static readonly Dictionary<string, GrpcLabel> Labels = new()
    {
        ["simple"] = GrpcLabel.Singular,
        ["facultatif"] = GrpcLabel.Optional,
        ["liste"] = GrpcLabel.Repeated,
        ["table"] = GrpcLabel.Map,
        ["choix"] = GrpcLabel.OneOf,
    };

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-grpc-").FullName;
    private readonly PassTime clock = new() { Now = new DateTimeOffset(2026, 12, 30, 9, 0, 0, TimeSpan.Zero) };
    private readonly PartnersOf companies = new(LumenBank);
    private readonly List<string> served = ["CreateRefund", "WatchRefunds", "SendReceipts", "Reconcile"];
    private readonly FileDescriptorSet contract = ProtoFiles.Compiled();

    private readonly FileApiOperationsStore operations;
    private readonly FileVisibilityJournal visibilities;
    private readonly TextsWithGrpc texts;
    private ApiOwner owner = ApiOwner.Of([Team]);
    private string? descriptor;
    private bool stopped;
    private bool beforeTheContracts;
    private CatalogueViewModel? found;
    private GrpcMethodsViewModel? listed;
    private GrpcMethodViewModel? opened;
    private DownloadedContract? file;
    private Exception? refusal;

    public GrpcMethodSteps()
    {
        operations = new FileApiOperationsStore(directory);
        visibilities = new FileVisibilityJournal(directory);
        texts = new TextsWithGrpc(
            new PublishedContractTexts(new ImportedContractTextsOfDesign(new CatalogueSources()), new ContractOperationsDescriptions(new YamlContractDescriptions()), NoEventOperations.Instance),
            new GrpcOfDesign(this),
            new ContractGrpcDescriptions(new GrpcDescriptions()));
        descriptor = ProtoFiles.InBase64(contract);
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private GrpcMethodViewModel Page => refusal is null ? opened! : throw refusal;

    private GrpcMethodDetailViewModel Detail => Page.Detail ?? throw new InvalidOperationException($"The method is not read: {Page.Reading}.");

    public void Dispose() => Directory.Delete(directory, recursive: true);

    /// <summary>The file the scenario shows is the one protoc read.</summary>
    [Given(@"^acme\.payments\.v1\.RefundService v1, service gRPC de payments-team, dont Microcks tient le fichier :$")]
    public static void TheFile(string text) => Assert.Equal(text.ReplaceLineEndings("\n").Trim(), ProtoFiles.Text(ProtoFiles.Refund).Trim());

    [Given("^le fichier importé (\\S+) :$")]
    public static void TheImportedFile(string name, string text) => Assert.Equal(text.ReplaceLineEndings("\n").Trim(), ProtoFiles.Text(name).Trim());

    [Given("^un champ de RefundRequest nommé « (.+) »$")]
    public void AFieldNamed(string name)
    {
        contract.File.Single(known => known.Name == ProtoFiles.Refund).MessageType.Single(message => message.Name == "RefundRequest").Field[0].Name = name;
        descriptor = ProtoFiles.InBase64(contract);
    }

    [Given("^Microcks ne tient pas le fichier (\\S+)$")]
    public void AMissingFile(string name)
    {
        contract.File.Remove(contract.File.Single(known => known.Name == name));
        descriptor = ProtoFiles.InBase64(contract);
    }

    [Given("^Microcks tient pour le service (un descripteur illisible|un fichier en proto2|aucun descripteur|un descripteur sans ce service|un message imbriqué sur 200 niveaux)$")]
    public void Unread(string what)
    {
        var refund = contract.File.Single(known => known.Name == ProtoFiles.Refund);
        switch (what)
        {
            case "un fichier en proto2":
                refund.ClearSyntax();
                break;
            case "un descripteur sans ce service":
                refund.Service.Clear();
                break;
            case "un message imbriqué sur 200 niveaux":
                refund.MessageType.Add(Enumerable.Range(0, 200).Aggregate(new DescriptorProto { Name = "Deep" }, (nested, _) => new DescriptorProto { Name = "Deep", NestedType = { nested } }));
                break;
        }

        descriptor = what switch
        {
            "un descripteur illisible" => "bm9uZQ==",
            "aucun descripteur" => null,
            _ => ProtoFiles.InBase64(contract),
        };
    }

    [Given("^Microcks sert aussi la méthode (\\S+)$")]
    public void AlsoServed(string method) => served.Add(method);

    [Given("^une passe faite avant que Foundry lise les services gRPC$")]
    public void APassBefore() => beforeTheContracts = true;

    [Given("^Microcks ne répond plus après une passe$")]
    public async Task NoLongerAnswers()
    {
        await PassAsync();
        stopped = true;
    }

    [Given("^le service est privé à payments-team$")]
    public Task Private() => ShownAsync(ApiVisibility.Private);

    [Given("^le service n'a pas de propriétaire$")]
    public void Unowned() => owner = ApiOwner.Common();

    [Given("^le service est public, et ouvert à Lumen Bank$")]
    public async Task OpenToTheOutside()
    {
        await ShownAsync(ApiVisibility.Public);
        await new DecidePartnerOpeningUseCase(this, companies, new FilePartnerDecisionJournal(directory), clock, SignedInUser.ManagerOf(Team.Value)).HandleAsync(
            new DecidePartnerOpeningCommand(new PartnerDecisionId(Guid.NewGuid()), new PartnerMove(new PartnerOpening(Refunds.Name, LumenBank.Id), PartnerDecisionKind.Opening), new PartnerDecider("Inès")), Stop);
    }

    [When("^Karim filtre le catalogue sur gRPC$")]
    public async Task KarimFilters()
    {
        await PassAsync();
        found = await new ReadCatalogueUseCase(this, operations, new StalenessThreshold(TimeSpan.FromDays(7)), clock, Karim)
            .HandleAsync(new ReadCatalogueQuery(CatalogueScopeChoice.All, new ApiProtocol("GRPC")), Stop);
    }

    [When("^Karim ouvre la page du service$")]
    public async Task KarimOpensTheService()
    {
        await PassAsync();
        listed = await ListedAsync();
    }

    [When("^Karim ouvre la méthode (\\S+)$")]
    public Task KarimOpens(string method) => OpenAsync(Refunds.Name, method, Karim);

    [When("^Léa, de Lumen Bank, ouvre la méthode (\\S+)$")]
    public Task LeaOpens(string method) => OpenAsync(Refunds.Name, method, PartnerUser.Of(LumenBank.Id.Value));

    [When("^Karim télécharge le contrat du service$")]
    public async Task KarimDownloads()
    {
        await PassAsync();
        file = await new DownloadContractUseCase(this, texts, new NoOtherContractTexts(), new SchemaTexts(new GraphQlOfDesign(new NoMicrocks()), new GrpcOfDesign(this)), Karim)
            .HandleAsync(new DownloadContractQuery(Refunds.Name), Stop);
    }

    [Then("^il lit le service (\\S+), version (\\S+)$")]
    public void TheService(string name, string version) =>
        Assert.Equal([(name, version, "GRPC")], found!.Apis.Select(api => (api.Api.Name.Value, api.Api.Version.Value, api.Protocol)));

    [Then("^le filtre offre « (.+) »$")]
    public void TheFilter(string protocols) => Assert.Equal(protocols, string.Join(", ", found!.Protocols.Select(protocol => protocol.Name)));

    [Then("^le service dit « (.+) »$")]
    public void TheServiceSays(string description) => Assert.Equal((GrpcReading.Read, description), (listed!.Reading, listed.Description));

    [Then("^il lit les méthodes :$")]
    public void TheMethods(Table expected) => Assert.Equal(
        expected.Rows.Select(row => (row["méthode"], row["description"], row["envoyé en flux"], row["reçu en flux"], row["dépréciée"])),
        listed!.Methods.Select(method => (method.Method, method.Description ?? string.Empty, Told(method.Streams!.Sent), Told(method.Streams.Received), Told(method.Deprecated))));

    [Then("^la méthode dit « (.+) »$")]
    public void TheMethodSays(string description) => Assert.Equal(description, Detail.Description);

    [Then("^il envoie le message (\\S+), « (.+) »$")]
    public void HeSends(string type, string description)
    {
        Assert.Equal((type, GrpcTypeKind.Message), (Detail.Sent.Type, Detail.Sent.Kind));
        Assert.Equal((type, description), (Detail.Sent.Messages[0].Name, Detail.Sent.Messages[0].Description!.Replace('\n', ' ')));
    }

    [Then("^le message envoyé (\\S+) a les champs :$")]
    public void TheFields(string message, Table expected) => Assert.Equal(
        expected.Rows.Select(row => (row["numéro"], row["nom"], row["type"], Labels[row["présence"]], row["choix"], row["sens"], row["déprécié"])),
        Sent(message).Fields.Select(field => (
            field.Number.ToString(System.Globalization.CultureInfo.InvariantCulture), field.Name, field.Key is null ? field.Type : $"map<{field.Key}, {field.Type}>",
            field.Label, field.Choice ?? string.Empty, field.Description ?? string.Empty, Told(field.Deprecated))));

    [Then("^le message envoyé (\\S+) réserve « (.+) »$")]
    public void Reserved(string message, string reserved) => Assert.Equal(reserved, string.Join(", ", Sent(message).Reserved));

    [Then("^il lit les messages (envoyés|reçus) « (.+) »$")]
    public void TheMessages(string way, string names)
    {
        var flow = way == "envoyés" ? Detail.Sent : Detail.Received;
        Assert.Equal((names, 0), (string.Join(", ", flow.Messages.Select(message => message.Name)), flow.LeftOut));
    }

    [Then("^l'énumération (\\S+), « (.+) », a les valeurs :$")]
    public void TheValues(string name, string description, Table expected)
    {
        var enumeration = Assert.Single(Detail.Enumerations);
        Assert.Equal((name, description), (enumeration.Name, enumeration.Description));
        Assert.Equal(
            expected.Rows.Select(row => (row["numéro"], row["valeur"], row["sens"], row["déprécié"])),
            enumeration.Values.Select(value => (value.Number.ToString(System.Globalization.CultureInfo.InvariantCulture), value.Name, value.Description ?? string.Empty, Told(value.Deprecated))));
    }

    [Then("^le champ envoyé (\\S+) a le type (\\S+), (connu de tous|introuvable)$")]
    public void TheTypeOfAField(string field, string type, string known)
    {
        var sent = Detail.Sent.Messages[0].Fields.Single(candidate => candidate.Name == field);
        Assert.Equal((type, known == "introuvable" ? GrpcTypeKind.Missing : GrpcTypeKind.WellKnown), (sent.Type, sent.Kind));
    }

    [Then("^les messages envoyés arrivent (seuls|en flux), ceux reçus (seuls|en flux)$")]
    public void TheStreams(string sent, string received) => Assert.Equal((sent == "en flux", received == "en flux"), (Detail.Sent.Streamed, Detail.Received.Streamed));

    [Then("^la page dit que le mock (.+)$")]
    public void TheMock(string said) => Assert.Equal(
        said switch
        {
            "sert la méthode entière" => GrpcServing.Whole,
            "ne rend qu'un message, puis ferme le flux" => GrpcServing.OneReceived,
            "n'accepte qu'un message" => GrpcServing.OneSent,
            _ => GrpcServing.OneEachWay,
        },
        Detail.Mock);

    [Then("^il reçoit « (.+) », identique au fichier que Microcks tient$")]
    public void HeDownloads(string name) =>
        Assert.Equal((name, ProtoFiles.Text(ProtoFiles.Refund), true, false, false), (file!.Name, file.Text, file.Proto, file.GraphQl, file.Json));

    [Then("^la page du service propose de le télécharger, et nomme le fichier importé « (.+) »$")]
    public async Task ThePageOffersIt(string imported)
    {
        Assert.True((await ApiPageAsync(null)).Downloadable);
        Assert.Equal([imported], (await ListedAsync()).Imports);
    }

    [Then("^il copie le message :$")]
    public void TheMessage(string message) => Assert.Equal(message.ReplaceLineEndings("\n"), Detail.Call!.Message);

    [Then("^il copie la commande :$")]
    public void TheCommand(string command) => Assert.Equal(command.ReplaceLineEndings("\n"), Detail.Call!.Command);

    [Then("^la page du service ne donne aucune adresse de mock$")]
    public async Task NoAddress()
    {
        var page = await ApiPageAsync(Page.Method);
        Assert.Equal((null, null), (page.MockAddress, page.Operation!.Trial));
        Assert.Equal("https://mocks.acme.test/#/services/acme.payments.v1.RefundService:v1?operation=CreateRefund", Page.MicrocksUrl);
    }

    /// <summary>The shell itself reads the command, where a grpcurl of the test only writes each word it was given: a text that left its quotes would print a word more.</summary>
    [Then("^la commande, lue par un shell, n'est qu'un grpcurl avec le même message$")]
    public async Task OnlyAGrpcurl()
    {
        var start = new ProcessStartInfo("/bin/sh") { RedirectStandardOutput = true, RedirectStandardError = true };
        start.Environment["MOCK_GRPC"] = "mocks.acme.test:9090";
        start.ArgumentList.Add("-c");
        start.ArgumentList.Add("grpcurl() { for word in \"$@\"; do printf '%s\\036' \"$word\"; done; }\n" + Detail.Call!.Command);
        using var shell = Process.Start(start)!;
        var said = await shell.StandardOutput.ReadToEndAsync(Stop);
        Assert.Empty(await shell.StandardError.ReadToEndAsync(Stop));
        await shell.WaitForExitAsync(Stop);

        var words = said.Split('\u001e');
        Assert.Equal(["-plaintext", "-d", "mocks.acme.test:9090", "acme.payments.v1.RefundService/CreateRefund", string.Empty], [.. words[..2], .. words[3..]]);
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(Detail.Call.Message), JsonNode.Parse(words[2])));
        Assert.Contains("echo INJECTED", words[2], StringComparison.Ordinal);
    }

    [Then("^la page dit qu'il manque le fichier « (.+) »$")]
    public void MissingFile(string name) => Assert.Equal([name], Detail.MissingFiles);

    [Then("^le message à copier ne donne pas (\\S+)$")]
    public void NotGiven(string field) => Assert.DoesNotContain(field, Detail.Call!.Message, StringComparison.Ordinal);

    [Then("^la page dit que le contrat est illisible, sans message ni commande$")]
    public void Unreadable() => Assert.Equal((GrpcReading.Unreadable, null), (Page.Reading, Page.Detail));

    [Then("^le service garde ses méthodes, sans description$")]
    public async Task KeepsItsMethods()
    {
        var page = await ListedAsync();
        Assert.Equal((GrpcReading.Unreadable, null, false), (page.Reading, page.Description, page.Deprecated));
        Assert.Equal(served.Select(name => new GrpcMethodLineViewModel(name, null, false, null)), page.Methods);
        Assert.Empty(page.Imports);
    }

    [Then("^la page dit que le contrat ne décrit pas cette méthode$")]
    public void Undescribed() => Assert.Equal((GrpcReading.Undescribed, null), (Page.Reading, Page.Detail));

    [Then("^la page dit que la prochaine passe lira la méthode$")]
    public async Task Awaited()
    {
        Assert.Equal((GrpcReading.Awaited, null), (Page.Reading, Page.Detail));
        Assert.Equal(GrpcReading.Awaited, (await ListedAsync()).Reading);
    }

    [Then("^il lit que la méthode est introuvable, et celles que le service sert$")]
    public void NotFound() => Assert.Equal(served, Assert.IsType<OperationNotFoundException>(refusal).Known);

    [Then("^il reçoit la même réponse que pour une API qui n'existe pas$")]
    public async Task AsForAnUnknownApi()
    {
        var hidden = Assert.IsType<ApiNotInCatalogueException>(refusal);
        Assert.IsType<ApiNotInCatalogueException>(await Record.ExceptionAsync(ListedAsync));
        await OpenAsync(new ApiName("acme-inexistante"), "CreateRefund", Karim);
        Assert.Equal(Assert.IsType<ApiNotInCatalogueException>(refusal).Message, hidden.Message);
    }

    [Then("^il lit qu'aucune équipe ne possède l'API$")]
    public async Task OwnedByNobody()
    {
        Assert.IsType<ApiWithoutOwnerException>(refusal);
        Assert.IsType<ApiWithoutOwnerException>(await Record.ExceptionAsync(ListedAsync));
    }

    [Then("^elle est refusée$")]
    public void ThePartnerIsRefused() => Assert.IsType<NotAnInternalUserException>(refusal);

    [Then("^ni la page de Léa ni la page publique ne disent un champ ou une description du contrat$")]
    public async Task NothingOutside()
    {
        var (journal, before) = (new FilePartnerDecisionJournal(directory), Files());
        var (partners, open) = (new FilePartnerCatalogueStore(directory), new FilePublicCatalogueStore(directory));
        await new ProjectPartnerCataloguesUseCase(this, PartnerContentOf.Of(operations), journal, companies, partners).HandleAsync(new ProjectPartnerCataloguesCommand(PassId.New()), Stop);
        await new ProjectPublicCatalogueUseCase(this, PublicContentOf.Of(operations), visibilities, journal, open).HandleAsync(new ProjectPublicCatalogueCommand(PassId.New()), Stop);

        var views = string.Join('\n', Files().Except(before).Select(File.ReadAllText));
        Assert.Contains("CreateRefund", views, StringComparison.Ordinal);
        Assert.All(["payment_id", "RefundRequest", "STATUS_PENDING", "Rembourse un paiement", "money.proto"], secret => Assert.DoesNotContain(secret, views, StringComparison.Ordinal));
        Assert.DoesNotContain("ProtoHeld", views, StringComparison.OrdinalIgnoreCase);
    }

    Task<InternalCatalogue?> IKeptCatalogueGateway.ReadAsync(CancellationToken cancellationToken) => Task.FromResult<InternalCatalogue?>(Catalogue());

    Task<PrivateApis> IKeptCatalogueGateway.PrivateApisAsync(CancellationToken cancellationToken) => visibilities.PrivateApisAsync(cancellationToken);

    ValueTask<PublishedGrpcService?> IMicrocksGrpcGateway.GrpcServiceOfAsync(ApiIdentity api, CancellationToken cancellationToken) => stopped
        ? throw new MicrocksUnavailableException()
        : ValueTask.FromResult<PublishedGrpcService?>(new(served) { Proto = ProtoFiles.Text(ProtoFiles.Refund), Descriptor = descriptor, Imported = [ProtoFiles.Text(ProtoFiles.Money)] });

    private InternalCatalogue Catalogue() => InternalCatalogue.Of(
        CatalogueEntries.MostRecentOf(
        [
            new CatalogueEntry(new ServedApi(Refunds, new ApiProtocol("GRPC")), new ApiImport(owner, new ImportDate(clock.Now))),
            new CatalogueEntry(new ServedApi(ApiIdentity.Of("acme-orders", "1.0.0"), ApiProtocol.Rest), new ApiImport(owner, new ImportDate(clock.Now))),
        ]),
        new CataloguePass(new CatalogueTimeline(clock.Now, VersionsInForce.Of([Refunds], [])), ProposedVersions.Of(VersionComparisons.None)));

    private Task ShownAsync(ApiVisibility visibility) => visibilities.RecordAsync(Refunds.Name, new VisibilityDecisionId(Guid.NewGuid()), new VisibilityDecision(
        new VisibilityChange(ApiVisibility.Internal, visibility), new VisibilityTrace(new VisibilityDecider("Claire", Team), clock.Now)), Stop);

    private async Task PassAsync()
    {
        if (beforeTheContracts)
        {
            await operations.WriteAsync(Refunds, new CatalogueOperationDescription([.. served.Select(key => new CatalogueOperation(key, null, null, []))]), new OperationsTraffic(clock.Now, []), [], Stop);
            return;
        }

        var sources = new CatalogueSources();
        await sources.WriteAsync(Catalogue(), Stop);
        await new ProjectApiOperationsUseCase(sources, texts, operations, sources, NoExampleRequests.Instance).HandleAsync(new ProjectApiOperationsCommand(PassId.New()), Stop);
    }

    private async Task OpenAsync(ApiName api, string method, IUserAuthorization person)
    {
        await PassAsync();
        refusal = await Record.ExceptionAsync(async () =>
            opened = await new ReadGrpcMethodUseCase(this, operations, operations, new MicrocksAddresses(Mocks, null), person).HandleAsync(new ReadGrpcMethodQuery(api, method), Stop));
    }

    private Task<GrpcMethodsViewModel> ListedAsync() => new ListGrpcMethodsUseCase(this, operations, operations, Karim).HandleAsync(new ListGrpcMethodsQuery(Refunds.Name), Stop);

    private Task<ApiOperationViewModel> ApiPageAsync(string? operation) =>
        new ReadApiOperationUseCase(this, operations, new CatalogueFreshness(new StalenessThreshold(TimeSpan.FromDays(7)), clock), Mocks, Karim)
            .HandleAsync(new ReadApiOperationQuery(Refunds.Name, operation), Stop);

    private GrpcMessageViewModel Sent(string message) => Detail.Sent.Messages.Single(candidate => candidate.Name == message);

    private string[] Files() => Directory.GetFiles(directory, "*", SearchOption.AllDirectories);

    private static string Told(bool said) => said ? "oui" : "non";
}
