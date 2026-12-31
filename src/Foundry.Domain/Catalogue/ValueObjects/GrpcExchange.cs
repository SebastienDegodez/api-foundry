namespace Foundry.Domain.Catalogue;

/// <summary>What goes each way in a call of a method.</summary>
public sealed record GrpcExchange(GrpcFlow Sent, GrpcFlow Received)
{
    /// <summary>What the mock of Microcks does of it.</summary>
    public GrpcServing Serving() => (Sent.Streamed, Received.Streamed) switch
    {
        (false, false) => GrpcServing.Whole,
        (false, true) => GrpcServing.OneReceived,
        (true, false) => GrpcServing.OneSent,
        _ => GrpcServing.OneEachWay,
    };
}
