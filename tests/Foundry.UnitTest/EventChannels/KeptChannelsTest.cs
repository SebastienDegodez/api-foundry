using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design.Published;
using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Messages;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.ProposalAdapters;
using Microsoft.Data.Sqlite;

namespace Foundry.UnitTest.EventChannels;

/// <summary>The channels a pass keeps beside the operations of an Events API: written, read back by each store, absent of a document written before them.</summary>
public sealed class KeptChannelsTest : IDisposable
{
    private static readonly ApiIdentity Orders = ApiIdentity.Of("orders-events", "1.0.0");
    private static readonly CatalogueFieldRules NoRule = new([], null, null, null, null, null, null, null);

    private static readonly CatalogueChannels Channels = new(true,
        [
            new CatalogueChannel("SUBSCRIBE orders", "sends", "orders", [Field("region")],
            [
                new CatalogueMessage("Listed", new CatalogueContent(true, new CatalogueFieldType("array", "object", null, null), [Field("[].id")]))
                {
                    Title = "Titre", Description = "Sens", ContentType = "application/json", Headers = new CatalogueContent(true, null, [Field("trace")]),
                },
            ]) { Description = "Annonce", Purpose = "Suivre", Servers = ["b", "gone"], Access = new CatalogueAccess(["plain"], false) },
            new CatalogueChannel("SUBSCRIBE everywhere", null, null, [], []),
            new CatalogueChannel("SUBSCRIBE huge", "sends", "huge", [], []) { TooLarge = true },
        ],
        [new CatalogueServer("a", "a.test", "kafka"), new CatalogueServer("b", null, null) { Description = "Le second", Access = new CatalogueAccess([], true) }, new CatalogueServer("c", null, null) { Unresolved = true }]);

    private static readonly CatalogueOperationDescription Described = new([new CatalogueOperation("SUBSCRIBE orders", null, null, [])]) { EventContractHeld = true, Channels = Channels };

    private static readonly OperationsTraffic NoTraffic = new(new DateTimeOffset(2026, 12, 20, 9, 0, 0, TimeSpan.Zero), []);
    private static readonly string[] Served = ["SUBSCRIBE orders", "SUBSCRIBE huge", "SUBSCRIBE gone"];

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-kept-channels-").FullName;

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(directory, recursive: true);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_store_gives_back_the_channels_it_wrote_and_none_for_another_version(bool files)
    {
        var (store, channels) = Store(files);
        await store.WriteAsync(Orders, Described, NoTraffic, [], Stop);

        Assert.Equivalent(Channels, await channels.ChannelsOfAsync(Orders, Stop), strict: true);
        Assert.Null(await channels.ChannelsOfAsync(ApiIdentity.Of("orders-events", "2.0.0"), Stop));
        var kept = await store.ReadAsync(Orders, Stop);
        Assert.Null(kept!.Channels);
        Assert.True(kept.EventContractHeld);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Operations_kept_without_their_channels_give_none(bool files)
    {
        var (store, channels) = Store(files);
        await store.WriteAsync(Orders, new CatalogueOperationDescription(Described.Operations), NoTraffic, [], Stop);

        Assert.Null(await channels.ChannelsOfAsync(Orders, Stop));
        Assert.False((await store.ReadAsync(Orders, Stop))!.EventContractHeld);
    }

    [Fact]
    public async Task The_page_names_the_fields_of_a_list_without_the_list_and_keeps_the_servers_of_the_channel()
    {
        var page = await PageAsync(new ApiProtocol("EVENT"), "SUBSCRIBE orders");

        Assert.Equal((Orders, "SUBSCRIBE orders", ChannelReading.Read), (page.Api, page.Operation, page.Reading));
        Assert.Equal(["id"], Assert.Single(page.Channel!.Messages).Payload.Fields.Select(field => field.Name));
        Assert.Equal(["b"], page.Servers.Select(server => server.Name));
    }

    [Theory]
    [InlineData("SUBSCRIBE huge", ChannelReading.TooLarge)]
    [InlineData("SUBSCRIBE gone", ChannelReading.Undescribed)]
    public async Task A_channel_that_is_not_read_comes_without_content(string operation, ChannelReading reading)
    {
        var page = await PageAsync(new ApiProtocol("EVENT"), operation);

        Assert.Equal((reading, null), (page.Reading, page.Channel));
        Assert.Empty(page.Servers);
    }

    [Fact]
    public async Task An_operation_of_a_REST_API_is_no_channel()
    {
        var refusal = await Assert.ThrowsAsync<OperationNotFoundException>(() => PageAsync(ApiProtocol.Rest, "SUBSCRIBE orders"));

        Assert.Equal(Served, refusal.Known);
    }

    [Fact]
    public async Task An_API_whose_operations_are_not_kept_yet_has_no_channel() =>
        Assert.Empty((await Assert.ThrowsAsync<OperationNotFoundException>(() => ReadAsync(new CatalogueStoreOf(new ApiProtocol("EVENT")), "SUBSCRIBE orders", SignedInUser.MemberOf("checkout")))).Known);

    [Fact]
    public async Task An_API_without_contract_yet_is_not_known_even_as_Events()
    {
        await new FileApiOperationsStore(directory).WriteAsync(Orders, Described, NoTraffic, [], Stop);

        await Assert.ThrowsAsync<ApiNotInCatalogueException>(() => ReadAsync(new CatalogueStoreOf(new ApiProtocol("EVENT"), proposed: true), "SUBSCRIBE orders", SignedInUser.MemberOf("checkout")));
    }

    [Fact]
    public async Task Without_catalogue_no_API_is_known() =>
        await Assert.ThrowsAsync<ApiNotInCatalogueException>(() => ReadAsync(new CatalogueStoreOf(null), "SUBSCRIBE orders", SignedInUser.MemberOf("checkout")));

    [Theory]
    [InlineData("EVENT", true, true)]
    [InlineData("EVENT", false, false)]
    [InlineData("REST", false, true)]
    [InlineData("GRAPHQL", false, false)]
    public async Task The_contract_is_offered_once_a_pass_held_it(string protocol, bool held, bool offered)
    {
        await new FileApiOperationsStore(directory).WriteAsync(Orders, Described with { EventContractHeld = held }, NoTraffic, [], Stop);

        var page = await new ReadApiOperationUseCase(new CatalogueStoreOf(new ApiProtocol(protocol)), new FileApiOperationsStore(directory),
            new CatalogueFreshness(new StalenessThreshold(TimeSpan.FromDays(7)), TimeProvider.System), new Uri("https://mocks.acme.test"), SignedInUser.MemberOf("checkout"))
            .HandleAsync(new ReadApiOperationQuery(Orders.Name, null), Stop);

        Assert.Equal(offered, page.Downloadable);
        Assert.Equal(protocol == "EVENT", page.MockAddress is null);
    }

    [Theory]
    [InlineData("REST", true)]
    [InlineData("EVENT", false)]
    [InlineData("GRAPHQL", false)]
    [InlineData("GRPC", false)]
    public async Task Only_the_traffic_of_a_REST_API_is_counted_and_told_to_an_agent(string protocol, bool counted)
    {
        const string name = "SUBSCRIBE orders";
        var store = new FileApiOperationsStore(directory);
        await store.WriteAsync(Orders, Described, OperationsTraffic.Of(NoTraffic.CountedAt, Described, null), [], Stop);
        var reading = new ReadApiOperationUseCase(new CatalogueStoreOf(new ApiProtocol(protocol)), store,
            new CatalogueFreshness(new StalenessThreshold(TimeSpan.FromDays(7)), TimeProvider.System), null, SignedInUser.MemberOf("checkout"));
        var wording = new MessagesOperationContextWording();

        var api = await reading.HandleAsync(new ReadApiOperationQuery(Orders.Name, null), Stop);
        var operation = await reading.HandleAsync(new ReadApiOperationQuery(Orders.Name, name), Stop);

        Assert.Equal((counted, counted, counted), (api.Traffic is not null, operation.Traffic is not null, operation.Operation!.Traffic is not null));
        Assert.All(
            [
                new WriteApiContextUseCase(wording).Handle(new WriteApiContextQuery(new CatalogueViewModel([]) { Protocols = ApiProtocols.Known }, api, Language.French)),
                new WriteOperationContextUseCase(wording).Handle(new WriteOperationContextQuery(operation, Language.French)),
            ],
            markdown => Assert.Equal(counted, markdown.Contains("0 opération observée sur 1", StringComparison.Ordinal)));
    }

    [Theory]
    [InlineData(ChannelDirection.Sends, "sends")]
    [InlineData(ChannelDirection.Receives, "receives")]
    [InlineData(ChannelDirection.Unsaid, null)]
    public void A_direction_the_contract_does_not_say_is_kept_as_none(ChannelDirection direction, string? kept) =>
        Assert.Equal(kept, Assert.Single(PublishedChannels.Of(new ContractChannels([new DescribedChannel("SEND orders", direction, null)], [])).Channels).Direction);

    [Fact]
    public async Task Microcks_not_answering_for_the_contract_to_download_is_said_so() =>
        await Assert.ThrowsAsync<CatalogueContractUnavailableException>(async () => await new EventContractTexts(new SilentContracts()).EventContractOfAsync(Orders, Stop));

    private async Task<EventChannelViewModel> PageAsync(ApiProtocol protocol, string operation)
    {
        CatalogueOperation[] served = [.. Served.Select(name => new CatalogueOperation(name, null, null, []))];
        await new FileApiOperationsStore(directory).WriteAsync(Orders, new CatalogueOperationDescription(served) { Channels = Channels }, NoTraffic, [], Stop);
        return await ReadAsync(new CatalogueStoreOf(protocol), operation, SignedInUser.MemberOf("checkout"));
    }

    private Task<EventChannelViewModel> ReadAsync(IKeptCatalogueGateway catalogue, string operation, IUserAuthorization person)
    {
        var operations = new FileApiOperationsStore(directory);
        return new ReadEventChannelUseCase(catalogue, operations, operations, null, person).HandleAsync(new ReadEventChannelQuery(Orders.Name, operation), Stop);
    }

    private (IApiOperationsStoreGateway Store, IKeptEventChannelsGateway Channels) Store(bool files)
    {
        if (files)
        {
            var kept = new FileApiOperationsStore(directory);
            return (kept, kept);
        }

        var rows = new SqliteApiOperationsStore(new SqliteStateDatabase(SqliteSchema.AppliedIn(directory)));
        return (rows, rows);
    }

    private static CatalogueField Field(string name) => new(name, "payload", new CatalogueFieldType("string", null, null, null), false, NoRule);

    private sealed class SilentContracts : IDesignEventContracts
    {
        public ValueTask<PublishedImportedContractText?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) => throw new MicrocksUnavailableException();
    }

    /// <summary>A catalogue of orders-events alone, served with this protocol, without contract when it is proposed; none written yet when there is none.</summary>
    private sealed class CatalogueStoreOf(ApiProtocol? protocol, bool proposed = false) : IKeptCatalogueGateway
    {
        private static readonly DateTimeOffset Pass = new(2026, 12, 20, 9, 0, 0, TimeSpan.Zero);
        private static readonly ApiOwner Payments = ApiOwner.Of([new TeamSpaceId("payments-team")]);
        private static readonly ContractProposal Proposal = new(new Foundry.Domain.Catalogue.ProposalReview(ProposalReviewState.InReview, new ReviewDates(Pass, null)), new ProposedShape([]));

        public Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult(protocol is null ? null : InternalCatalogue.Of(
            [proposed ? CatalogueEntry.WithoutContract(new ServedApi(Orders, protocol), Payments, Proposal) : new CatalogueEntry(new ServedApi(Orders, protocol), new ApiImport(Payments, new ImportDate(null)))], Pass));

        public Task<PrivateApis> PrivateApisAsync(CancellationToken cancellationToken) => Task.FromResult(PrivateApis.Of(new Dictionary<ApiName, VisibilityDecisions>()));
    }
}
