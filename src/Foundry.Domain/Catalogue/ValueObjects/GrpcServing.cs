namespace Foundry.Domain.Catalogue;

/// <summary>What the mock of Microcks does of the streams of a method it holds an example of: it takes one message and gives one, whatever the method says.</summary>
public enum GrpcServing
{
    /// <summary>The whole method: one message sent, one received.</summary>
    Whole,

    /// <summary>It gives a single message of the stream received, then ends it.</summary>
    OneReceived,

    /// <summary>It takes a single message of the stream sent, and refuses a second one.</summary>
    OneSent,

    /// <summary>Both.</summary>
    OneEachWay,
}
