namespace Foundry.Domain.Catalogue;

/// <summary>Whether Microcks sends the messages of an operation of an Events API by itself, else why it does not.</summary>
public enum EventMockStanding
{
    /// <summary>It sends them, at the interval of the operation.</summary>
    Sent,

    /// <summary>Microcks does not tell whether it sends over any protocol of the operation: none is one it serves as shipped.</summary>
    Unconfirmed,

    /// <summary>The component of Microcks that sends messages is not switched on.</summary>
    NoComponent,

    /// <summary>The operation asks for no sending: its interval is zero.</summary>
    Stopped,

    /// <summary>The operation asks for an interval this Microcks does not serve.</summary>
    IntervalNotServed,

    /// <summary>It answers a message it receives, and sends none before.</summary>
    OnRequest,

    /// <summary>Microcks holds no example it sends by itself.</summary>
    NoExample,

    /// <summary>The operation names no protocol Foundry knows how Microcks sends over.</summary>
    NoProtocol,
}
