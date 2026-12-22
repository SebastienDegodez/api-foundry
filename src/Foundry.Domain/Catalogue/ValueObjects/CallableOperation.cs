namespace Foundry.Domain.Catalogue;

/// <summary>
/// An operation of the contract in force a person calls by its <c>operationId</c> (FR-501), the name
/// <c>foundry client generate --ops</c> takes too: its key (<c>POST /payments/{paymentId}/refunds</c>) and its fields. It
/// turns what the person types into the request of the operation.
/// </summary>
public sealed record CallableOperation(OperationName Name, CallableFields Fields)
{
    /// <summary>The verb of the operation: <c>POST</c>.</summary>
    public string Method => Parts()[0];

    /// <summary>
    /// The request these arguments make; refused with <see cref="CallArgumentRefusedException"/> when the contract does not
    /// take them.
    /// </summary>
    public OperationCall Called(CallArguments arguments)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        var path = new CallablePath(Parts()[1]).Filled(arguments.Values);
        Fields.Require(arguments);
        return new OperationCall(
            new CallRequest(new CallAddress(path, Fields.Filled(CallPlace.Query, arguments)), Fields.Body(arguments)),
            Fields.Filled(CallPlace.Header, arguments));
    }

    private string[] Parts() => Name.Key.Value.Split(' ', 2);
}
