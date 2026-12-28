using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="DescribeOperationQuery"/> (P5.3): the inputs, the outputs and the errors of an operation, from the page the
/// catalogue serves, never from a second reading of the contract (NFR-P05). Nothing is sent to the mock. Refused as a call of the
/// operation: with <see cref="OperationNotFoundException"/> for one the contract does not name, and with
/// <see cref="ApiWithoutOwnerException"/> for an API no team owns. What the instance does not know is told, never given as empty.
/// </summary>
public sealed class DescribeOperationUseCase(IOperationDescriptionsGateway operations)
{
    public async Task<DescribedOperationViewModel> HandleAsync(DescribeOperationQuery query, CancellationToken cancellationToken)
    {
        var served = await operations.ServedAsync(query.Api, query.Operation, cancellationToken);
        served.Api.RequireOwner(query.Api);
        return DescribedOperationViewModel.Of(served);
    }
}
