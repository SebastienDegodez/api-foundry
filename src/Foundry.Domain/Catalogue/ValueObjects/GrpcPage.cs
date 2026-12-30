namespace Foundry.Domain.Catalogue;

/// <summary>The messages a person reads each way of a call.</summary>
public sealed record GrpcPage(GrpcMessages Sent, GrpcMessages Received)
{
    /// <summary>The characters beyond which a page is not written.</summary>
    private const long Most = 5_000_000;

    public static GrpcPage Of(GrpcTypes types, GrpcExchange exchange)
    {
        ArgumentNullException.ThrowIfNull(exchange);
        return new(GrpcMessages.Of(types, exchange.Sent.Type), GrpcMessages.Of(types, exchange.Received.Type));
    }

    /// <summary>The enumerations their fields name, each once.</summary>
    public IEnumerable<GrpcEnumeration> Enumerations(GrpcTypes types) => Sent.Enumerations(types).Concat(Received.Enumerations(types)).DistinctBy(values => values.Name());

    /// <summary>Whether a page can hold all of it, counted no further than it can.</summary>
    public bool Fits(GrpcTypes types)
    {
        var written = 0L;
        return Sent.Shown.Concat(Received.Shown).SelectMany(message => message.Weights()).Concat(Enumerations(types).SelectMany(values => values.Weights()))
            .All(weight => (written += weight) <= Most);
    }
}
