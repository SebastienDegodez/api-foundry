namespace Foundry.Domain.Catalogue;

/// <summary>
/// An operation of the contract in force a person calls by its <c>operationId</c> (FR-501), the name
/// <c>foundry client generate --ops</c> takes too: its key (<c>POST /payments/{paymentId}/refunds</c>) and what the
/// contract says of its request and of its answers. It turns what the person types into the request of the operation.
/// </summary>
public sealed record CallableOperation(OperationName Name, CallableContract Contract)
{
    /// <summary>The verb of the operation: <c>POST</c>.</summary>
    public string Method => Parts()[0];

    /// <summary>
    /// Refuses with <see cref="WriteOnRecetteRefusedException"/> an operation that is not a reading (<c>GET</c>, <c>HEAD</c>):
    /// what a call writes on a recette stays there for its other callers.
    /// </summary>
    public void RequireReading()
    {
        if (Method is not ("GET" or "HEAD"))
        {
            throw new WriteOnRecetteRefusedException(Name.Shown(), Method);
        }
    }

    /// <summary>
    /// The request these arguments make; refused with <see cref="CallArgumentRefusedException"/> when the contract does not
    /// take them.
    /// </summary>
    public OperationCall Called(CallArguments arguments)
    {
        var path = new CallablePath(Parts()[1]).Filled(arguments.Values);
        Contract.Fields.Require(arguments);
        return new OperationCall(
            new CallRequest(new CallAddress(new CallPath(path, []), Contract.Fields.Filled(CallPlace.Query, arguments)), Contract.Fields.Body(arguments)),
            Contract.Fields.Filled(CallPlace.Header, arguments));
    }

    /// <summary>What an answer of this status is for the contract of the operation (FR-503).</summary>
    public CallOutcome OutcomeOf(int status) => Contract.Responses.OutcomeOf(status);

    private string[] Parts() => Name.Key.Value.Split(' ', 2);
}
