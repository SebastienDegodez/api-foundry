using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.ProposalAdapters;
using Microsoft.Data.Sqlite;

namespace Foundry.UnitTest.ChannelMocks;

/// <summary>The mock a pass keeps beside the channels of an Events API: within its bounds, written and read back by each store, absent of a document written before it.</summary>
public sealed class KeptMocksTest : IDisposable
{
    private static readonly ApiIdentity Orders = ApiIdentity.Of("orders-events", "1.0.0");
    private static readonly OperationsTraffic NoTraffic = new(new DateTimeOffset(2026, 12, 20, 9, 0, 0, TimeSpan.Zero), []);

    private static readonly CatalogueChannels Channels = CatalogueChannels.Unreadable with
    {
        Mocks = new CatalogueEventMocks(true, [3], [new CatalogueEventBroker("KAFKA", "kafka.acme.test")],
        [
            new CatalogueEventMock("SUBSCRIBE orders", 3, ["KAFKA"], ["orders"], [new CatalogueEventExample("a", [new CatalogueEventHeader("trace", "t")], "{}") { OfContract = true }]) { LeftOut = 2, ChannelsLeftOut = 1 },
            new CatalogueEventMock("RECEIVE ask", 0, [], [], [new CatalogueEventExample("b", [], "")]) { OnRequest = true },
        ]),
    };

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-kept-mocks-").FullName;

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(directory, recursive: true);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_store_gives_back_the_mock_it_wrote(bool files)
    {
        var (store, channels) = Store(files);
        await store.WriteAsync(Orders, new CatalogueOperationDescription([]) { Channels = Channels }, NoTraffic, [], Stop);

        Assert.Equivalent(Channels, await channels.ChannelsOfAsync(Orders, Stop), strict: true);
    }

    [Fact]
    public void Channels_kept_before_their_mock_are_read_without_it()
    {
        var before = """{"name":"orders-events","version":"1.0.0","channels":{"readable":true,"channels":[{"operation":"SUBSCRIBE orders","direction":"sends","address":"orders","parameters":[],"messages":[{"name":"Created","payload":{"readable":true,"type":null,"fields":[]}}]}],"servers":[]}}""";

        var channels = JsonSerializer.Deserialize(before, StoredOperationsJson.Default.StoredChannels)!.Channels!;

        Assert.Null(channels.Mocks);
        Assert.Null(Assert.Single(Assert.Single(channels.Channels).Messages).ExampleNames);
    }

    [Fact]
    public void Fifty_examples_of_an_operation_are_kept_and_the_others_counted()
    {
        var operation = Assert.Single(Kept(Enumerable.Range(1, 53).Select(number => Example("e" + number, "{}"))).Operations);

        Assert.Equal((50, 3), (operation.Examples.Count, operation.LeftOut));
    }

    [Fact]
    public void An_example_too_large_is_left_out_whole_and_a_smaller_one_still_kept()
    {
        var operation = Assert.Single(Kept([Example("a", new string('x', 499_990)), Example("trop", new string('x', 20)), Example("b", "{}")]).Operations);

        Assert.Equal(["a", "b"], operation.Examples.Select(example => example.Name));
        Assert.Equal(1, operation.LeftOut);
    }

    [Theory]
    [InlineData(499_994, 0)]
    [InlineData(499_995, 1)]
    public void The_name_and_the_headers_count_as_the_content_does(int content, int leftOut) =>
        Assert.Equal(leftOut, Assert.Single(Kept([new EventMockExample("ab", [KeyValuePair.Create("cd", "ef")], new string('x', content))]).Operations).LeftOut);

    [Fact]
    public void The_channels_are_those_of_every_example_each_once_whatever_examples_are_kept()
    {
        EventMockExample[] examples = [Example("trop", new string('x', 500_001)) with { Channel = "orders/eu" }, Example("b", "{}") with { Channel = "orders/us" }, Example("c", "{}") with { Channel = "orders/eu" }, Example("d", "{}")];

        var operation = Assert.Single(Kept(examples).Operations);

        Assert.Equal(["orders/eu", "orders/us"], operation.Channels);
        Assert.Equal((0, 1), (operation.ChannelsLeftOut, operation.LeftOut));
    }

    [Theory]
    [InlineData(100, 0)]
    [InlineData(101, 1)]
    public void A_hundred_channels_of_an_operation_are_kept_and_the_others_counted(int sent, int leftOut)
    {
        var operation = Assert.Single(Kept(Enumerable.Range(1, sent).Select(number => Example("e" + number, "{}") with { Channel = "orders/" + number })).Operations);

        Assert.Equal((100, leftOut), (operation.Channels.Count, operation.ChannelsLeftOut));
    }

    [Fact]
    public async Task Microcks_not_answering_for_the_mock_leaves_what_was_kept_before() =>
        await Assert.ThrowsAsync<CatalogueContractUnavailableException>(async () => await new TextsWithEventMocks(new Texts(Channels), new Mocks(() => throw new MicrocksUnavailableException())).EventOperationsAsync(Orders, Stop));

    [Fact]
    public async Task An_API_Microcks_no_longer_holds_has_no_mock()
    {
        Assert.Null(await new TextsWithEventMocks(new Texts(null), new Mocks(() => throw new InvalidOperationException())).EventOperationsAsync(Orders, Stop));
        Assert.Null((await new TextsWithEventMocks(new Texts(Channels), new Mocks(() => null)).EventOperationsAsync(Orders, Stop))!.Channels!.Mocks);
    }

    [Fact]
    public async Task The_texts_and_the_operations_of_the_other_APIs_are_those_it_is_given()
    {
        var texts = new TextsWithEventMocks(new Texts(null), new Mocks(() => null));

        Assert.Equal("contract", (await texts.TextOfAsync(Orders, Stop))!.Content);
        Assert.Equal("text", (await texts.OperationsAsync("text", Stop))!.Description);
    }

    private static CatalogueEventMocks Kept(IEnumerable<EventMockExample> examples) =>
        PublishedEventMocks.Of(new EventMocks(new EventMockComponent(true, [], []), [new EventOperationMock("SUBSCRIBE orders", 3, [], [.. examples])]));

    private static EventMockExample Example(string name, string content) => new(name, [], content);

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

    private sealed class Mocks(Func<EventMocks?> told) : IDesignEventMocks
    {
        public ValueTask<EventMocks?> MocksOfAsync(ApiIdentity api, CancellationToken cancellationToken) => ValueTask.FromResult(told());
    }

    /// <summary>The operations of an Events API with these channels; none when there is none.</summary>
    private sealed class Texts(CatalogueChannels? channels) : IApiContractTextsGateway
    {
        public ValueTask<ImportedContractText?> TextOfAsync(ApiIdentity api, CancellationToken cancellationToken) => ValueTask.FromResult<ImportedContractText?>(new ImportedContractText("a.yaml", "contract"));

        public ValueTask<CatalogueOperationDescription?> OperationsAsync(string content, CancellationToken cancellationToken) =>
            ValueTask.FromResult<CatalogueOperationDescription?>(new CatalogueOperationDescription([]) { Description = content });

        public ValueTask<CatalogueOperationDescription?> EventOperationsAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            ValueTask.FromResult(channels is null ? null : new CatalogueOperationDescription([]) { Channels = channels });
    }
}
