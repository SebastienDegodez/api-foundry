using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="CallOperationQuery"/> (FR-501, FR-502): finds the operation in the internal view of the catalogue, makes
/// its request from the fields and types of the contract, and sends it to the mock of the API through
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
    public async Task<CalledOperationViewModel> HandleAsync(CallOperationQuery query, CancellationToken cancellationToken)
    {
        var served = await operations.ServedAsync(query.Api, query.Operation, cancellationToken);
        var mock = served.Api.MockOf(query.Api) ?? throw new MockAddressUnknownException();
        var request = CallExchange.Of(served.Operation, query.Arguments, bodies);
        var answer = await mocks.SendAsync(request.Call.On(mock), request.Sent, cancellationToken);
        return CallExchange.Told(served.Operation, answer, bodies);
    }
}
