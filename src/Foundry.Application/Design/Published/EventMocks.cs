namespace Foundry.Application.Design.Published;

/// <summary>The mock of an Events API as Microcks tells it: the component that sends its messages, and its operations.</summary>
public sealed record EventMocks(EventMockComponent Component, IReadOnlyList<EventOperationMock> Operations);

/// <summary>
/// The component of Microcks that sends messages: whether it is switched on, the intervals it serves in seconds, none when Microcks does not
/// tell them, and the address of the broker of each protocol it tells.
/// </summary>
public sealed record EventMockComponent(bool Enabled, IReadOnlyList<int> Intervals, IReadOnlyList<EventMockBroker> Brokers);

/// <summary>The address of the broker of a protocol, named as Microcks writes it (<c>KAFKA</c>).</summary>
public sealed record EventMockBroker(string Protocol, string Address);

/// <summary>
/// The mock of an operation, named as Microcks names it (<c>SUBSCRIBE orders/created</c>): every how many seconds it is sent, zero for never,
/// over which protocols, and its examples.
/// </summary>
public sealed record EventOperationMock(string Operation, int EverySeconds, IReadOnlyList<string> Protocols, IReadOnlyList<EventMockExample> Examples)
{
    /// <summary>Whether Microcks answers a message it receives, rather than send at an interval.</summary>
    public bool OnRequest { get; init; }
}

/// <summary>An example of a message: its name, its headers and its content as Microcks holds them.</summary>
public sealed record EventMockExample(string Name, IReadOnlyList<KeyValuePair<string, string>> Headers, string Content)
{
    /// <summary>The channel Microcks sends it on, its parameters given (<c>orders/eu/created</c>); none for one it does not send by itself.</summary>
    public string? Channel { get; init; }

    /// <summary>Whether the contract itself gives it, rather than another file imported beside it.</summary>
    public bool OfContract { get; init; }
}
