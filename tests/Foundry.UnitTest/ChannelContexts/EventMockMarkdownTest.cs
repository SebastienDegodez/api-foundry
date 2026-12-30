using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;

namespace Foundry.UnitTest.ChannelContexts;

/// <summary>The examples and the mock in the Markdown of a channel, by the keys of their labels: which values are written, how many are not, and where to listen.</summary>
public sealed class EventMockMarkdownTest
{
    private const string Mock = "operation.context.line(ui.channels.mock.";
    private static readonly CatalogueContent Nothing = new(true, null, []);
    private static readonly CatalogueChannel OfTwo = new("SEND sendCreated", null, null, [], [new("A", Nothing), new("B", Nothing) { Title = "Le second" }]);

    [Fact]
    public void An_example_says_its_message_among_several_whether_it_was_reviewed_and_where_it_comes_from()
    {
        var examples = Examples(OfTwo, 0, Example("un") with { Message = 1, Reviewed = true, OfContract = true }, Example("deux"));

        Assert.Equal(
            "T\n\n```text\nun\noperation.context.line(ui.channels.message; B · Le second)\nui.channels.examples.reviewed\nui.channels.examples.ofContract\n```\n\nchannel.context.example.withheld\n\n"
            + "T\n\n```text\ndeux\nui.channels.examples.notReviewed\nui.channels.examples.ofOtherFile\n```\n\nui.channels.examples.unplaced\n\nchannel.context.example.withheld\n\n", examples);
    }

    [Fact]
    public void The_only_message_of_a_channel_is_not_said_beside_each_example() => Assert.Equal(
        "T\n\n```text\nun\nui.channels.examples.notReviewed\nui.channels.examples.ofOtherFile\n```\n\nchannel.context.example.withheld\n\n"
        + "T\n\n```text\ndeux\nui.channels.examples.notReviewed\nui.channels.examples.ofOtherFile\n```\n\nchannel.context.example.withheld\n\n",
        Examples(OfTwo with { Messages = [new("A", Nothing)] }, 0, Example("un") with { Message = 0 }, Example("deux")));

    [Fact]
    public void An_example_an_agent_may_read_is_written_with_its_headers_or_that_it_is_empty() => Assert.Equal(
        "T\n\n```text\nun\nui.channels.examples.notReviewed\nui.channels.examples.ofOtherFile\n```\n\nui.channels.examples.headers\n\nT\n\n```text\nk: v\nl: w\n```\n\nui.channels.examples.payload\n\nT\n\n```text\n{}\n```\n\n"
        + "T\n\n```text\ndeux\nui.channels.examples.notReviewed\nui.channels.examples.ofOtherFile\n```\n\nui.channels.examples.payload\n\nT\n\n```text\nui.channels.examples.empty\n```\n\n",
        Examples(OfTwo with { Messages = [] }, 0, Example("un") with { ReadableByAgents = true, Headers = [new("k", "v"), new("l", "w")] }, Example("deux") with { ReadableByAgents = true, Content = string.Empty }));

    [Fact]
    public void Those_too_long_are_counted_apart_from_those_withheld_and_from_those_Foundry_left_out()
    {
        var examples = Examples(OfTwo with { Messages = [] }, 1,
            Example("retenu"), Example("court") with { ReadableByAgents = true }, Example("long") with { ReadableByAgents = true, Content = new string('x', 50_000) }, Example("dernier") with { ReadableByAgents = true });

        Assert.Equal((1, 1), (examples.Split("example.withheld").Length - 1, examples.Split("examples.payload").Length - 1));
        Assert.EndsWith("```\n\nchannel.context.example.cut.many(2)\n\nui.channels.examples.leftOut.one\n\n", examples, StringComparison.Ordinal);
    }

    [Fact]
    public void When_every_example_is_left_out_none_is_said_missing() => Assert.Equal("ui.channels.examples.leftOut.many(1,200)\n\n", Examples(OfTwo, 1200));

    [Fact]
    public void Where_Microcks_sends_is_said_in_the_words_of_the_protocol_with_the_interval()
    {
        var mock = new EventMockViewModel(EventMockStanding.Sent, 10, [new("KAFKA", true, "k:1", ["a", "b"]), new("WS", true, "h", ["/x", "/y"]), new("MQTT", false, null, ["m"])], [], 0) { DestinationsLeftOut = 1 };

        Assert.Equal(
            "ui.channels.mock.sent(10)\n\n"
            + $"T\n\n```text\n{Mock}protocol; Kafka)\n{Mock}broker; k:1)\n{Mock}topic; a)\n{Mock}topic; b)\n{Mock}interval; ui.channels.mock.interval.seconds(10))\n```\n\n"
            + $"T\n\n```text\n{Mock}protocol; WebSocket)\n{Mock}address; h/x)\n{Mock}address; h/y)\n{Mock}interval; ui.channels.mock.interval.seconds(10))\n```\n\n"
            + $"T\n\n```text\n{Mock}protocol; MQTT)\n{Mock}topic; m)\n```\n\nui.channels.mock.protocolUnconfirmed(MQTT)\n\nui.channels.mock.brokerUnknown\n\n"
            + "ui.channels.mock.leftOut.one\n\n", Listening(mock));
    }

    [Fact]
    public void When_Microcks_tells_of_no_protocol_that_it_sends_the_doubt_is_said_once_without_interval() => Assert.Equal(
        $"ui.channels.mock.unconfirmed\n\nT\n\n```text\n{Mock}protocol; NATS)\n{Mock}broker; n:1)\n{Mock}subject; s)\n```\n\nui.channels.mock.leftOut.many(2)\n\n",
        Listening(new EventMockViewModel(EventMockStanding.Unconfirmed, null, [new("NATS", false, "n:1", ["s"])], [], 0) { DestinationsLeftOut = 2 }));

    [Theory]
    [InlineData("MQTT", "MQTT", "broker", "topic")]
    [InlineData("AMQP", "AMQP", "broker", "exchange")]
    [InlineData("GOOGLEPUBSUB", "Google Pub/Sub", "project", "topic")]
    [InlineData("SQS", "Amazon SQS", "region", "queue")]
    [InlineData("SNS", "Amazon SNS", "region", "topic")]
    [InlineData("IBMMQ", "IBM MQ", "broker", "queue")]
    [InlineData("PULSAR", "PULSAR", "broker", "topic")]
    public void Each_protocol_has_its_own_words(string protocol, string name, string broker, string destination) => Assert.Contains(
        $"{Mock}protocol; {name})\n{Mock}{broker}; b)\n{Mock}{destination}; d)\n```",
        Listening(new EventMockViewModel(EventMockStanding.Unconfirmed, null, [new(protocol, false, "b", ["d"])], [], 0)), StringComparison.Ordinal);

    [Fact]
    public void Without_broker_a_WebSocket_gives_its_path() => Assert.Contains(
        $"{Mock}protocol; WebSocket)\n{Mock}path; /x)\n", Listening(new EventMockViewModel(EventMockStanding.Sent, null, [new("WS", true, null, ["/x"])], [], 0)), StringComparison.Ordinal);

    private static EventExampleViewModel Example(string name) => new(name, null, [], "{}");

    private static string Examples(CatalogueChannel channel, int leftOut, params EventExampleViewModel[] examples) =>
        Written(channel, new EventMockViewModel(EventMockStanding.Stopped, null, [], examples, leftOut)).Split("## ui.channels.examples\n\n")[1].Split("## ")[0];

    private static string Listening(EventMockViewModel mock) => Written(OfTwo, mock).Split("## ui.channels.mock\n\n")[1].Split("## ")[0];

    private static string Written(CatalogueChannel channel, EventMockViewModel mock) => ChannelMarkdownTest.Written(ChannelMarkdownTest.Page(channel, mock));
}
