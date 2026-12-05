namespace Foundry.Domain.Design;

/// <summary>The side of an observed call a field is read from: its request or its response (E2.16).</summary>
internal enum CallSide
{
    Request,
    Response,
}

/// <summary>What a <see cref="CallSide"/> reads and writes.</summary>
internal static class CallSideExtensions
{
    /// <summary>The body of this side.</summary>
    internal static ObservedDocument DocumentIn(this CallSide side, ObservedBodies bodies) => side switch
    {
        CallSide.Request => bodies.Request,
        CallSide.Response => bodies.Response,
        _ => throw new ArgumentOutOfRangeException(nameof(side), side, null),
    };

    /// <summary>
    /// Where the field sits in an example: <c>request.parameters.name</c>, <c>request.body.quantity</c>,
    /// <c>response.body.size</c>.
    /// </summary>
    internal static ValuePath PathOf(this CallSide side, RequestField field) => side switch
    {
        CallSide.Request => field.ValuePath(),
        CallSide.Response => field.Path().InResponseBody(),
        _ => throw new ArgumentOutOfRangeException(nameof(side), side, null),
    };

    /// <summary>The exchange with the body field at <c>path</c> of this side set to <c>value</c> (E2.14, E2.15).</summary>
    internal static ExampleExchange Rewritten(this CallSide side, ExampleExchange exchange, FieldPath path, ExampleValue value) => side switch
    {
        CallSide.Request => new ExampleExchange(exchange.Request.WithBodyField(path, value), exchange.Response),
        CallSide.Response => new ExampleExchange(exchange.Request, exchange.Response.WithBodyField(path, value)),
        _ => throw new ArgumentOutOfRangeException(nameof(side), side, null),
    };
}
