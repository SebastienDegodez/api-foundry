using System.Text.Json.Serialization;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The mock of an Events API as the catalogue keeps it beside its channels: whether Microcks has its component that sends messages, the
/// intervals it serves in seconds, the brokers it tells, and the mock of each operation. The shape is the one stored: its property names and
/// their order are the stored JSON, which must not change.
/// </summary>
public sealed record CatalogueEventMocks(
    bool Enabled, IReadOnlyList<int> Intervals, IReadOnlyList<CatalogueEventBroker> Brokers, IReadOnlyList<CatalogueEventMock> Operations)
{
    internal EventMockSender Sender() => new(Enabled, Intervals.ToValueList());

    internal string? BrokerOf(string protocol) => Brokers.FirstOrDefault(broker => broker.Protocol == protocol)?.Address;
}

/// <summary>The address of the broker of a protocol, named as Microcks writes it (<c>KAFKA</c>).</summary>
public sealed record CatalogueEventBroker(string Protocol, string Address);

/// <summary>
/// The mock of an operation, named as Microcks names it: every how many seconds it is sent, zero for never, over which protocols,
/// the channels of all its examples, each once (<c>orders/eu/created</c>), and the examples a page can show.
/// </summary>
public sealed record CatalogueEventMock(
    string Operation, int EverySeconds, IReadOnlyList<string> Protocols, IReadOnlyList<string> Channels, IReadOnlyList<CatalogueEventExample> Examples)
{
    /// <summary>Whether Microcks answers a message it receives, rather than send at an interval.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool OnRequest { get; init; }

    /// <summary>How many examples Foundry left out: Microcks holds more than a page can show.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int LeftOut { get; init; }

    /// <summary>How many channels Foundry left out, beyond what a page can show.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int ChannelsLeftOut { get; init; }

    internal EventMock Sent() => new(new EventMockPace(EverySeconds, OnRequest), new EventMockRoutes(Protocols.ToValueList(), Channels.ToValueList()));
}

/// <summary>An example of a message: its name, its headers and its content as Microcks holds them.</summary>
public sealed record CatalogueEventExample(string Name, IReadOnlyList<CatalogueEventHeader> Headers, string Content)
{
    /// <summary>Whether the contract itself gives it, rather than another file imported beside it.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool OfContract { get; init; }
}

/// <summary>A header of an example of a message.</summary>
public sealed record CatalogueEventHeader(string Name, string Value);
