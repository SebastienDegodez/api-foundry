using System.Text.Json.Nodes;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.Microcks;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;
using Foundry.UnitTest.ProposalAdapters;
using Microsoft.Data.Sqlite;

namespace Foundry.UnitTest.GrpcMethods;

/// <summary>The contract a pass keeps beside the methods of a gRPC service: written, read back by each store, absent of a document written before.</summary>
public sealed class KeptGrpcTest : IDisposable
{
    private static readonly ApiIdentity Refunds = ApiIdentity.Of("acme.payments.v1.RefundService", "v1");
    private static readonly ApiProtocol Grpc = new("GRPC");
    private static readonly SignedInUser Karim = SignedInUser.MemberOf("checkout");
    private static readonly OperationsTraffic NoTraffic = new(new DateTimeOffset(2026, 12, 30, 9, 0, 0, TimeSpan.Zero), []);
    private static readonly string[] Served = ["CreateRefund", "Gone"];

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-kept-grpc-").FullName;

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(directory, recursive: true);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_store_gives_back_the_contract_it_wrote_and_none_for_another_version(bool files)
    {
        var described = await DescribedAsync();
        var (store, contracts) = Store(files);
        await store.WriteAsync(Refunds, described, NoTraffic, [], Stop);

        Assert.Equivalent(described.Grpc, await contracts.GrpcOfAsync(Refunds, Stop), strict: true);
        Assert.Null(await contracts.GrpcOfAsync(ApiIdentity.Of(Refunds.Name.Value, "v2"), Stop));
        var kept = await store.ReadAsync(Refunds, Stop);
        Assert.Equal((null, true), (kept!.Grpc, kept.GrpcProtoHeld));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Methods_kept_without_their_contract_give_none(bool files)
    {
        var (store, contracts) = Store(files);
        await store.WriteAsync(Refunds, new CatalogueOperationDescription((await DescribedAsync()).Operations), NoTraffic, [], Stop);

        Assert.Null(await contracts.GrpcOfAsync(Refunds, Stop));
        Assert.False((await store.ReadAsync(Refunds, Stop))!.GrpcProtoHeld);
    }

    /// <summary>What this version keeps is only added beside what the version before reads: the methods, their names and the traffic.</summary>
    [Fact]
    public async Task What_is_kept_is_added_to_what_the_version_before_reads()
    {
        await new FileApiOperationsStore(directory).WriteAsync(Refunds, await DescribedAsync(), NoTraffic, [], Stop);
        var document = JsonNode.Parse(await File.ReadAllTextAsync(Directory.GetFiles(directory, "*.json", SearchOption.AllDirectories).Single(), Stop))!.AsObject();

        Assert.True(document.Remove("grpc"));
        Assert.Equal(["name", "version", "operations", "traffic", "requests"], document.Select(property => property.Key));
        Assert.True(document["operations"]!.AsObject().Remove("grpcProtoHeld"));
        Assert.Equal(["operations"], document["operations"]!.AsObject().Select(property => property.Key));
        Assert.Equal(Served, document["operations"]!["operations"]!.AsArray().Select(operation => operation!["key"]!.GetValue<string>()));
    }

    [Fact]
    public void Each_field_is_kept_by_the_word_of_its_label_and_one_of_a_later_version_is_left_out()
    {
        string[] labels = ["singular", "optional", "required", "repeated", "map", "oneOf"];
        var described = new ContractGrpc([], [new(".a.A", [.. Enum.GetValues<DescribedGrpcLabel>().Select(label => new DescribedGrpcField("x", 1, "string", label))], [])], []);

        var kept = PublishedGrpc.Of(described);

        Assert.Equal(labels, kept.Messages[0].Fields.Select(field => field.Label));
        Assert.Equal(Enum.GetValues<GrpcLabel>(), kept.Types().Message(".a.A")!.Members.Fields.Select(field => field.Occurrence().Label));
        Assert.Equal((null, null, null), (kept.Messages[0].Reserved, kept.Imports, kept.MissingFiles));
        Assert.Empty(new CatalogueGrpc(true, [], [new(".a.A", [new("x", 1, "string", "tomorrow")])], []).Types().Message(".a.A")!.Members.Fields);
    }

    [Fact]
    public async Task The_list_says_nothing_of_a_method_the_contract_does_not_describe()
    {
        await new FileApiOperationsStore(directory).WriteAsync(Refunds, await DescribedAsync(), NoTraffic, [], Stop);

        var page = await ListAsync(new CatalogueOf(Grpc));

        Assert.Equal((Refunds, GrpcReading.Read, false), (page.Api, page.Reading, page.Deprecated));
        Assert.Equal([new GrpcMethodLineViewModel("CreateRefund", "Rembourse un paiement", false, new(false, false)), new("Gone", null, false, null)], page.Methods);
    }

    [Fact]
    public async Task What_the_contract_says_deprecated_is_said_of_the_service_of_a_message_and_of_an_enumeration()
    {
        var contract = new CatalogueGrpc(true, [new("CreateRefund", ".acme.payments.v1.A", ".acme.payments.v1.Lost") { Deprecated = true }],
            [new(".acme.payments.v1.A", [new("e", 1, ".acme.payments.v1.E", "singular")]) { Deprecated = true }], [new(".acme.payments.v1.E", []) { Deprecated = true }])
        { Deprecated = true };
        await new FileApiOperationsStore(directory).WriteAsync(Refunds, await DescribedAsync() with { Grpc = contract }, NoTraffic, [], Stop);

        Assert.True((await ListAsync(new CatalogueOf(Grpc))).Deprecated);
        var detail = (await ReadAsync(new CatalogueOf(Grpc))).Detail!;
        Assert.True(detail.Deprecated && detail.Sent.Messages[0].Deprecated && detail.Enumerations[0].Deprecated);
        Assert.Equal(GrpcTypeKind.Enumeration, detail.Sent.Messages[0].Fields[0].Kind);
        Assert.Equal((GrpcTypeKind.Missing, "Lost", 0), (detail.Received.Kind, detail.Received.Type, detail.Received.Messages.Count));
        Assert.Empty(detail.MissingFiles);
    }

    [Fact]
    public async Task A_method_whose_messages_no_page_can_hold_says_so()
    {
        var contract = new CatalogueGrpc(true, [new("CreateRefund", ".a.A", ".a.A")], [new(".a.A", []) { Description = new string('a', 2_600_000) }], []);
        await new FileApiOperationsStore(directory).WriteAsync(Refunds, await DescribedAsync() with { Grpc = contract }, NoTraffic, [], Stop);

        var page = await ReadAsync(new CatalogueOf(Grpc));

        Assert.Equal((GrpcReading.TooLarge, null), (page.Reading, page.Detail));
    }

    [Fact]
    public async Task Before_the_first_pass_the_list_is_empty_and_says_it_waits()
    {
        var page = await ListAsync(new CatalogueOf(Grpc));

        Assert.Equal(GrpcReading.Awaited, page.Reading);
        Assert.Empty(page.Methods);
        Assert.Empty((await Assert.ThrowsAsync<OperationNotFoundException>(() => ReadAsync(new CatalogueOf(Grpc)))).Known);
    }

    [Fact]
    public async Task Without_Microcks_a_method_is_read_without_its_console()
    {
        await new FileApiOperationsStore(directory).WriteAsync(Refunds, await DescribedAsync(), NoTraffic, [], Stop);

        var page = await ReadAsync(new CatalogueOf(Grpc));

        Assert.Equal((Refunds, "CreateRefund", GrpcReading.Read, null), (page.Api, page.Method, page.Reading, page.MicrocksUrl));
    }

    [Theory]
    [InlineData("REST", false)]
    [InlineData("GRAPHQL", false)]
    [InlineData("GRPC", true)]
    [InlineData(null, false)]
    public async Task An_API_that_is_no_gRPC_service_in_force_is_not_known(string? protocol, bool proposed)
    {
        var catalogue = new CatalogueOf(protocol is null ? null : new ApiProtocol(protocol), proposed);

        await Assert.ThrowsAsync<ApiNotInCatalogueException>(() => ReadAsync(catalogue));
        await Assert.ThrowsAsync<ApiNotInCatalogueException>(() => ListAsync(catalogue));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_file_is_offered_once_a_pass_held_it_and_no_address_of_a_mock_is_given(bool held)
    {
        await new FileApiOperationsStore(directory).WriteAsync(Refunds, await DescribedAsync() with { GrpcProtoHeld = held }, NoTraffic, [], Stop);

        var page = await new ReadApiOperationUseCase(new CatalogueOf(Grpc), new FileApiOperationsStore(directory),
            new CatalogueFreshness(new StalenessThreshold(TimeSpan.FromDays(7)), TimeProvider.System), new Uri("https://mocks.acme.test"), Karim).HandleAsync(new ReadApiOperationQuery(Refunds.Name, null), Stop);

        Assert.Equal((held, null, true, false), (page.Downloadable, page.MockAddress, page.ServesGrpc(), page.ServesGraphQl()));
    }

    [Fact]
    public async Task A_service_Microcks_does_not_hold_describes_nothing_and_is_no_file()
    {
        Assert.Null(await Texts(new Microcks(null, false)).GrpcOperationsAsync(Refunds, Stop));
        Assert.Null(await Files(new Microcks(null, false)).ProtoOfAsync(Refunds, Stop));
        Assert.Null(await Files(new Microcks(new(Served), false)).ProtoOfAsync(Refunds, Stop));
        await Assert.ThrowsAsync<CatalogueContractUnavailableException>(() => DownloadAsync(new Microcks(new(Served), false)));
        Assert.Equal("message A {}", (await DownloadAsync(new Microcks(new(Served) { Proto = "message A {}" }, false))).Text);
    }

    [Fact]
    public async Task A_descriptor_without_its_files_is_described_without_a_comment()
    {
        var described = await Texts(new Microcks(new(Served) { Descriptor = ProtoFiles.InBase64(ProtoFiles.Compiled()) }, false)).GrpcOperationsAsync(Refunds, Stop);

        Assert.Equal((false, true, null), (described!.GrpcProtoHeld, described.Grpc!.Readable, described.Grpc.Methods[0].Description));
    }

    [Fact]
    public async Task Microcks_not_answering_is_the_catalogue_s_refusal()
    {
        await Assert.ThrowsAsync<CatalogueContractUnavailableException>(async () => await Texts(new Microcks(null, true)).GrpcOperationsAsync(Refunds, Stop));
        await Assert.ThrowsAsync<CatalogueContractUnavailableException>(async () => await Files(new Microcks(null, true)).ProtoOfAsync(Refunds, Stop));
    }

    [Fact]
    public async Task The_other_texts_are_those_read_without_it()
    {
        var texts = Texts(new Microcks(null, true));

        Assert.Equal("texte", (await texts.TextOfAsync(Refunds, Stop))!.Content);
        Assert.Equal(["opération"], (await texts.OperationsAsync("rien", Stop))!.Operations.Select(operation => operation.Key));
        Assert.Equal(["événement"], (await texts.EventOperationsAsync(Refunds, Stop))!.Operations.Select(operation => operation.Key));
        Assert.Equal(["requête"], (await texts.GraphQlOperationsAsync(Refunds, Stop))!.Operations.Select(operation => operation.Key));
        Assert.Null(await ((IApiContractTextsGateway)new OtherTexts()).GrpcOperationsAsync(Refunds, Stop));
    }

    private static async Task<CatalogueOperationDescription> DescribedAsync() => (await Texts(new Microcks(
        new(Served) { Proto = ProtoFiles.Text(ProtoFiles.Refund), Descriptor = ProtoFiles.InBase64(ProtoFiles.Compiled()), Imported = [ProtoFiles.Text(ProtoFiles.Money)] }, false)).GrpcOperationsAsync(Refunds, Stop))!;

    private static TextsWithGrpc Texts(Microcks microcks) => new(new OtherTexts(), new GrpcOfDesign(microcks), new ContractGrpcDescriptions(new GrpcDescriptions()));

    private static SchemaTexts Files(Microcks microcks) => new(new GraphQlOfDesign(new NoMicrocks()), new GrpcOfDesign(microcks));

    private static Task<DownloadedContract> DownloadAsync(Microcks microcks) =>
        new DownloadContractUseCase(new CatalogueOf(Grpc), Texts(microcks), new NoOtherContractTexts(), Files(microcks), Karim).HandleAsync(new DownloadContractQuery(Refunds.Name), Stop);

    private Task<GrpcMethodsViewModel> ListAsync(CatalogueOf catalogue)
    {
        var operations = new FileApiOperationsStore(directory);
        return new ListGrpcMethodsUseCase(catalogue, operations, operations, Karim).HandleAsync(new ListGrpcMethodsQuery(Refunds.Name), Stop);
    }

    private Task<GrpcMethodViewModel> ReadAsync(CatalogueOf catalogue)
    {
        var operations = new FileApiOperationsStore(directory);
        return new ReadGrpcMethodUseCase(catalogue, operations, operations, new MicrocksAddresses(null, null), Karim).HandleAsync(new ReadGrpcMethodQuery(Refunds.Name, "CreateRefund"), Stop);
    }

    private (IApiOperationsStoreGateway Store, IKeptGrpcGateway Contracts) Store(bool files)
    {
        if (files)
        {
            var kept = new FileApiOperationsStore(directory);
            return (kept, kept);
        }

        var rows = new SqliteApiOperationsStore(new SqliteStateDatabase(SqliteSchema.AppliedIn(directory)));
        return (rows, rows);
    }

    /// <summary>A Microcks that holds this service, or does not answer.</summary>
    private sealed class Microcks(PublishedGrpcService? service, bool silent) : IMicrocksGrpcGateway
    {
        public ValueTask<PublishedGrpcService?> GrpcServiceOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            silent ? ValueTask.FromException<PublishedGrpcService?>(new MicrocksUnavailableException()) : ValueTask.FromResult(service);
    }

    private sealed class OtherTexts : IApiContractTextsGateway
    {
        public ValueTask<ImportedContractText?> TextOfAsync(ApiIdentity api, CancellationToken cancellationToken) => ValueTask.FromResult<ImportedContractText?>(new("a", "texte"));

        public ValueTask<CatalogueOperationDescription?> OperationsAsync(string content, CancellationToken cancellationToken) => Named("opération");

        public ValueTask<CatalogueOperationDescription?> EventOperationsAsync(ApiIdentity api, CancellationToken cancellationToken) => Named("événement");

        public ValueTask<CatalogueOperationDescription?> GraphQlOperationsAsync(ApiIdentity api, CancellationToken cancellationToken) => Named("requête");

        private static ValueTask<CatalogueOperationDescription?> Named(string key) => ValueTask.FromResult<CatalogueOperationDescription?>(new([new(key, null, null, [])]));
    }

    /// <summary>A catalogue of the service alone, served with this protocol, without contract when it is proposed; none written yet when there is none.</summary>
    private sealed class CatalogueOf(ApiProtocol? protocol, bool proposed = false) : IKeptCatalogueGateway
    {
        private static readonly DateTimeOffset Pass = new(2026, 12, 30, 9, 0, 0, TimeSpan.Zero);
        private static readonly ApiOwner Payments = ApiOwner.Of([new TeamSpaceId("payments-team")]);
        private static readonly ContractProposal Proposal = new(new Foundry.Domain.Catalogue.ProposalReview(ProposalReviewState.InReview, new ReviewDates(Pass, null)), new ProposedShape([]));

        public Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult(protocol is null ? null : InternalCatalogue.Of(
            [proposed ? CatalogueEntry.WithoutContract(new ServedApi(Refunds, protocol), Payments, Proposal) : new CatalogueEntry(new ServedApi(Refunds, protocol), new ApiImport(Payments, new ImportDate(null)))], Pass));

        public Task<PrivateApis> PrivateApisAsync(CancellationToken cancellationToken) => Task.FromResult(PrivateApis.Of(new Dictionary<ApiName, VisibilityDecisions>()));
    }
}
