namespace Foundry.Domain.Catalogue;

/// <summary>What a person sends to call a GraphQL operation, and the types they choose among to read what they receive.</summary>
public sealed record GraphQlExchange(GraphQlSent Sent, GraphQlTypeReadings Received)
{
    /// <summary>The characters beyond which a page is not written: a short schema whose types name one another could ask for one without end.</summary>
    private const long Most = 5_000_000;

    public static GraphQlExchange Of(GraphQlTypes types, GraphQlOperation operation)
    {
        ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(operation);
        return new(GraphQlSent.Of(types, operation.Field), GraphQlTypeReadings.OfResult(types, operation.Field));
    }

    /// <summary>Whether a page can hold all of it, counted no further than it can.</summary>
    public bool FitsAPage(GraphQlTypes types)
    {
        ArgumentNullException.ThrowIfNull(types);
        var written = 0L;
        return Sent.Arguments.Weights(types).Concat(Sent.Beside.Weights(types)).Concat(Received.Weights(types)).All(weight => (written += weight) <= Most);
    }
}
