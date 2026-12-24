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
    public async Task<CallableOperationsViewModel> HandleAsync(ListCallableOperationsQuery query, CancellationToken cancellationToken)
    {
        var served = await operations.ServedAsync(query.Api, cancellationToken);
        served.Api.RequireCallable(query.Api);
        return new CallableOperationsViewModel(
            served.Version,
            [.. served.Operations.GroupBy(operation => operation.Group).Select(group => new OperationGroupViewModel(group.Key, [.. group.Select(Listed)]))]);
    }

    private static CallableOperationViewModel Listed(GroupedSignature operation) =>
        new(operation.Signature.Name.Identifier, operation.Signature.Name.Key, operation.Signature.IsCallable(), operation.Signature.Name.Writes(), operation.Signature.Arguments());
}
