namespace Foundry.Application.Catalogue;

/// <summary>
/// The words of the examples of a message and of its mock, chosen as the page of the channel chooses them (webui <c>channelMocks.ts</c>) and
/// not yet said in a language: where an example comes from, whether Microcks sends them, and where to listen in the words of the protocol.
/// </summary>
internal static class EventMockWords
{
    private const string Mock = "ui.channels.mock.";
    private const string WebSocket = "WS";

    /// <summary>The name of each protocol, never translated, and what it calls its address and its destination.</summary>
    private static readonly Dictionary<string, (string Name, string Broker, string Destination)> Protocols = new(StringComparer.Ordinal)
    {
        ["KAFKA"] = ("Kafka", "broker", "topic"),
        ["MQTT"] = ("MQTT", "broker", "topic"),
        ["AMQP"] = ("AMQP", "broker", "exchange"),
        ["NATS"] = ("NATS", "broker", "subject"),
        [WebSocket] = ("WebSocket", "address", "path"),
        ["GOOGLEPUBSUB"] = ("Google Pub/Sub", "project", "topic"),
        ["SQS"] = ("Amazon SQS", "region", "queue"),
        ["SNS"] = ("Amazon SNS", "region", "topic"),
        ["IBMMQ"] = ("IBM MQ", "broker", "queue"),
    };

    /// <summary>« Microcks envoie les exemples toutes les 3 secondes. », or why it does not.</summary>
    internal static Phrase Standing(EventMockViewModel? mock) => mock is null
        ? ChannelWords.Label(Mock + "awaited")
        : ChannelWords.LabelOf(Mock, mock.Standing, mock.EverySeconds is { } seconds ? [OperationContextWords.Count(seconds)] : []);

    /// <summary>Where to listen over one protocol: its name, its broker and its destinations, and every how many seconds when Microcks is known to send over it.</summary>
    internal static IReadOnlyList<Phrase> Listening(EventMockTargetViewModel target, int? everySeconds) =>
    [
        ChannelWords.Line(Mock + "protocol", WordsOf(target).Name),
        .. Places(target),
        .. everySeconds is { } seconds && target.Confirmed ? [ChannelWords.Line(Mock + "interval", ChannelWords.Label(Mock + "interval.seconds", OperationContextWords.Count(seconds)))] : (Phrase[])[],
    ];

    /// <summary>What Microcks does not tell of this protocol: whether it sends over it, beside another it does send over, and the address.</summary>
    internal static IReadOnlyList<Phrase> Untold(EventMockTargetViewModel target, bool sent) =>
    [
        .. target.Confirmed || !sent ? [] : (Phrase[])[ChannelWords.Label(Mock + "protocolUnconfirmed", WordsOf(target).Name)],
        .. target.Broker is null ? [ChannelWords.Label(Mock + "brokerUnknown")] : (Phrase[])[],
    ];

    /// <summary>How many destinations, or examples, Foundry left out; none when it left none.</summary>
    internal static Phrase? LeftOut(string key, int count) => count switch
    {
        0 => null,
        1 => ChannelWords.Label(key + ".leftOut.one"),
        _ => ChannelWords.Label(key + ".leftOut.many", OperationContextWords.Count(count)),
    };

    /// <summary>An example: its name, its message when it is known among several, whether a person reviewed it, and where it comes from.</summary>
    internal static IReadOnlyList<Phrase> Example(EventExampleViewModel example, IReadOnlyList<CatalogueMessage> messages) =>
    [
        example.Name,
        .. example.Message is { } place && messages.Count > 1 ? [ChannelWords.MessageLine(messages[place], place)] : (Phrase[])[],
        ChannelWords.Label(example.Reviewed ? "ui.channels.examples.reviewed" : "ui.channels.examples.notReviewed"),
        ChannelWords.Label(example.OfContract ? "ui.channels.examples.ofContract" : "ui.channels.examples.ofOtherFile"),
    ];

    /// <summary>A WebSocket is one address, its path after the host; any other protocol has its broker, then its destinations.</summary>
    private static IEnumerable<Phrase> Places(EventMockTargetViewModel target)
    {
        var words = WordsOf(target);
        return target switch
        {
            { Broker: null } => target.Destinations.Select(destination => ChannelWords.Line(Mock + words.Destination, destination)),
            { Protocol: WebSocket } => target.Destinations.Select(path => ChannelWords.Line(Mock + words.Broker, target.Broker + path)),
            _ => target.Destinations.Select(destination => ChannelWords.Line(Mock + words.Destination, destination)).Prepend(ChannelWords.Line(Mock + words.Broker, target.Broker)),
        };
    }

    private static (string Name, string Broker, string Destination) WordsOf(EventMockTargetViewModel target) =>
        Protocols.GetValueOrDefault(target.Protocol, (target.Protocol, "broker", "topic"));
}
