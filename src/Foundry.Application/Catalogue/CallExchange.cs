using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// What <see cref="CallOperationUseCase"/> and <see cref="CallRecetteOperationUseCase"/> share (FR-501, FR-503): the request the
/// arguments of a person make of an operation, and what an answer is for the contract, whichever target gave it.
/// </summary>
internal static class CallExchange
{
    private const string Json = "application/json";

    /// <summary>The call these arguments make, and its request, in JSON, the one language the command line speaks.</summary>
    public static (OperationCall Call, MockRequest Sent) Of(CallableOperation operation, CallArguments arguments, ICallBodies bodies)
    {
        var call = operation.Called(arguments);
        var body = bodies.Written(call.Request.Body);
        var headers = new Dictionary<string, string>(call.HeaderTexts(), StringComparer.OrdinalIgnoreCase) { ["Accept"] = Json };
        if (body.Length > 0)
        {
            headers["Content-Type"] = Json;
        }

        return (call, new MockRequest(operation.Method, headers, body));
    }

    /// <summary>The answer as it is, with what it is for the contract and the code and message of a declared error.</summary>
    public static CalledOperationViewModel Told(CallableOperation operation, MockAnswer answer, ICallBodies bodies)
    {
        var outcome = operation.OutcomeOf(answer.Status);
        return new CalledOperationViewModel(
            outcome,
            new MockAnswerViewModel(answer.Status, answer.MediaType, answer.Body),
            outcome == CallOutcome.DeclaredError ? bodies.ErrorOf(answer.Body) : null);
    }
}
