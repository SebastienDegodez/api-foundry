using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ContractCompatibility;

namespace Foundry.UnitTest.ChannelMocks;

/// <summary>Under which message an example is shown, from the names the contract gives its examples: Microcks does not tell it.</summary>
public sealed class EventExamplePlaceTest
{
    private const string Operation = "SUBSCRIBE orders";
    private static readonly CatalogueContent Nothing = new(true, null, []);
    private static readonly CatalogueEntry Orders = new(new ServedApi(ApiIdentity.Of("orders-events", "1.0.0"), ApiProtocol.Events), new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(null)));

    [Fact]
    public void The_only_message_of_a_channel_has_every_example()
    {
        Assert.Equal([0, 0], PlacesOf([Message()], Example("a", ofContract: true), Example("b", ofContract: false)));
    }

    [Fact]
    public void Among_several_messages_the_contract_alone_tells_and_only_when_one_names_it()
    {
        CatalogueMessage[] messages = [Message(), Message("a", "twice"), Message("b", "twice")];

        Assert.Equal([1, 2, null, null, null], PlacesOf(messages, Example("a", true), Example("b", true), Example("twice", true), Example("c", true), Example("a", ofContract: false)));
    }

    // An example Foundry generates starts with the name of its message (E1.11): the longest name tells it, and only once it was delivered.
    [Theory]
    [InlineData("OrderPaid nominal", 1)]
    [InlineData("Order nominal", 0)]
    [InlineData("OrderPaidLate nominal", null)]
    [InlineData("Order paid nominal", 2)]
    [InlineData("nominal", null)]
    public void An_example_delivered_through_Foundry_tells_its_message_by_its_name(string name, int? place)
    {
        CatalogueMessage[] messages = [Named("Order"), Named("OrderPaid"), Named("Order paid"), Message(), Named(string.Empty)];
        var delivered = new DeliveredApiExample(new ExampleOfOperation(new OperationKey(Operation), name),
            new ExampleTrace(new ExampleMaking(new ExampleAnswer("nominal", null), new ValueList<string>([])), new ExampleProof(new ExampleEndorsement(new ExampleReviewer("Inès", DateTimeOffset.UnixEpoch), DateTimeOffset.UnixEpoch), null)));

        Assert.Equal([place], PlacesOf(Orders.ExaminedAs(ApiExamples.Of([delivered])), messages, Example(name, ofContract: false)));
        Assert.Equal([null], PlacesOf(Orders.ExaminedAs(ApiExamples.Of([delivered])), messages, Example(name, ofContract: true)));
        Assert.Equal([null], PlacesOf(messages, Example(name, ofContract: false)));
    }

    [Fact]
    public void Without_a_message_read_no_example_has_one() => Assert.Equal([null], PlacesOf([], Example("a", true)));

    [Fact]
    public void The_messages_of_another_operation_tell_nothing()
    {
        var kept = Kept([], Example("a", true)) with { Channels = [new CatalogueChannel("PUBLISH orders", null, null, [], [Message("a")])] };

        Assert.Null(Assert.Single(EventMockViewModel.Of(Orders, Operation, kept, null)!.Examples).Message);
    }

    [Fact]
    public void An_operation_without_mock_kept_has_none()
    {
        Assert.Null(EventMockViewModel.Of(Orders, Operation, null, null));
        Assert.Null(EventMockViewModel.Of(Orders, Operation, CatalogueChannels.Unreadable, null));
        Assert.Null(EventMockViewModel.Of(Orders, "SUBSCRIBE other", Kept([], Example("a", true)), null));
    }

    [Fact]
    public void The_page_does_not_say_the_names_the_contract_gives() => Assert.Null(Message("a").OnItsPage().ExampleNames);

    [Theory]
    [InlineData("asyncapi: 2.6.0\nchannels: {orders: {subscribe: {message: {examples: [{name: a, payload: {}}, {payload: {}}, {name: b}], payload: {}}}}}", "a,b")]
    [InlineData("asyncapi: 3.0.0\nchannels: {orders: {messages: {created: {examples: [{name: c}]}}}}\noperations: {o: {action: send, channel: {$ref: '#/channels/orders'}}}", "c")]
    [InlineData("asyncapi: 2.6.0\nchannels: {orders: {subscribe: {message: {payload: {}}}}}", "")]
    public void The_contract_names_its_examples(string contract, string names) =>
        Assert.Equal(names, string.Join(",", Assert.Single(Assert.Single(new YamlChannelDescriptions().Channels(contract).Channels).Messages).ExampleNames));

    private static IEnumerable<int?> PlacesOf(CatalogueMessage[] messages, params CatalogueEventExample[] examples) => PlacesOf(Orders, messages, examples);

    private static IEnumerable<int?> PlacesOf(CatalogueEntry entry, CatalogueMessage[] messages, params CatalogueEventExample[] examples) =>
        EventMockViewModel.Of(entry, Operation, Kept(messages, examples), null)!.Examples.Select(example => example.Message);

    private static CatalogueChannels Kept(CatalogueMessage[] messages, params CatalogueEventExample[] examples) =>
        new(true, [new CatalogueChannel(Operation, null, null, [], messages)], []) { Mocks = new CatalogueEventMocks(false, [], [], [new CatalogueEventMock(Operation, 3, [], [], examples)]) };

    private static CatalogueMessage Named(string name) => new(name, Nothing);

    private static CatalogueMessage Message(params string[] examples) => new(null, Nothing) { ExampleNames = examples.Length == 0 ? null : examples };

    private static CatalogueEventExample Example(string name, bool ofContract) => new(name, [], "{}") { OfContract = ofContract };
}
