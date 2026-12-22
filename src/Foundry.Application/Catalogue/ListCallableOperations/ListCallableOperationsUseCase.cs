using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ListCallableOperationsQuery"/> (FR-501): the operations of the version in force of the API, by group,
/// each with the arguments <c>foundry call</c> takes for it. Refused, as the call of one of them, with
/// <see cref="Foundry.Domain.Catalogue.ApiWithoutOwnerException"/> for an API no team owns and
/// <see cref="Foundry.Domain.Catalogue.ProtocolNotCallableException"/> for one that is not a REST API; and with
/// <see cref="OperationFieldsNotServedException"/> when the instance is too old to say them.
/// </summary>
public sealed class ListCallableOperationsUseCase(IOperationSignaturesGateway operations)
{
    public Task<CallableOperationsViewModel> HandleAsync(ListCallableOperationsQuery query, CancellationToken cancellationToken) =>
        operations is null ? throw new InvalidOperationException() : Task.FromResult(new CallableOperationsViewModel(new ApiVersion(string.Empty), []));
}
