using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="CallOperationQuery"/> (FR-501, FR-502): finds the operation in the internal view of the catalogue, makes
/// its request from the fields and types of the contract, and sends it to the mock of the API, its one target, through
/// <see cref="IMicrocksMocksGateway"/>, which carries no identity: the answer of the mock as it is, whatever its status, with
/// what it is for the contract and the code and message of a declared error (FR-503).
/// Refused before anything is sent with <see cref="OperationNotFoundException"/> for an operation the contract does not name,
/// <see cref="ApiWithoutOwnerException"/> for an API no team owns, <see cref="MockAddressUnknownException"/>
/// without the address of a mock, <see cref="DeclaredResponsesUnknownException"/> or
/// <see cref="DeclaredResponsesNotServedException"/> when the instance does not say which responses the contract declares, and <see cref="CallArgumentRefusedException"/> for arguments the contract
/// does not take; <see cref="MockUnreachableException"/> when the mock does not answer.
/// </summary>
public sealed class CallOperationUseCase(ICallableOperationsGateway operations, ICallBodies bodies, IMicrocksMocksGateway mocks)
{
    private const string Json = "application/json";

    public async Task<CalledOperationViewModel> HandleAsync(CallOperationQuery query, CancellationToken cancellationToken)
    {
        var served = await operations.ServedAsync(query.Api, query.Operation, cancellationToken);
        var mock = served.Api.MockOf(query.Api) ?? throw new MockAddressUnknownException();
        var call = served.Operation.Called(query.Arguments);
        var body = bodies.Written(call.Request.Body);
        var answer = await mocks.SendAsync(call.On(mock), new MockRequest(served.Operation.Method, Headers(call, body), body), cancellationToken);
        var outcome = served.Operation.OutcomeOf(answer.Status);
        return new CalledOperationViewModel(
            outcome,
            new MockAnswerViewModel(answer.Status, answer.MediaType, answer.Body),
            outcome == CallOutcome.DeclaredError ? bodies.ErrorOf(answer.Body) : null);
    }

    /// <summary>The headers of the call, and those of JSON, the one language the command line speaks.</summary>
    private static Dictionary<string, string> Headers(OperationCall call, string body)
    {
        var headers = new Dictionary<string, string>(call.HeaderTexts(), StringComparer.OrdinalIgnoreCase) { ["Accept"] = Json };
        if (body.Length > 0)
        {
            headers["Content-Type"] = Json;
        }
        return headers;
    }
}
