using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.FoundryInstances;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="ICallableOperationsGateway"/> (FR-501, FR-502): asks the Foundry instance, with the person's
/// identity, for the page of the operation (<c>GET /api/portal/apis/{name}/operations/{operation}</c>), and reads the owner of
/// the API, the address of its mock, the fields of the request with their types and rules, the accesses that open the
/// operation, and the statuses the contract declares (<see cref="DeclaredResponsesUnknownException"/> when the page says it does not know them,
/// <see cref="DeclaredResponsesNotServedException"/> when it has no such field, as an older instance). An operation the version in
/// force does not name, or names only by its verb and path, as it has no <c>operationId</c>, is
/// <see cref="OperationNotFoundException"/>, as <c>foundry client generate --ops</c> does not take it either; any other
/// refusal passes as it is (<see cref="FoundryRefusedException"/>), in the person's language.
/// </summary>
internal sealed class PortalCallableOperations(FoundryInstance foundry) : ICallableOperationsGateway
{
    public async Task<ServedOperation> ServedAsync(ApiName api, OperationId operation, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(operation);
        try
        {
            var page = PortalPages.ApiPage(await foundry.ApiOperationAsync(api.Value, operation.Text, cancellationToken));
            var served = page.Path("operation");
            return new ServedOperation(ApiOf(page), PortalPages.NameOf(served) is { Identifier: { } named } name && named == operation
                ? new CallableOperation(name, new CallableContract(PortalPages.FieldsOf(served.Path("fields")), ResponsesOf(served, api)))
                : throw new OperationNotFoundException(api, operation.Text))
            { Accesses = AccessesOf(served) };
        }
        catch (FoundryRefusedException refused) when (refused.Reason == OperationNotFoundException.Reason)
        {
            throw new OperationNotFoundException(api, operation.Text);
        }
    }

    private static CallableApi ApiOf(JsonTree page) => new(PortalPages.OwnerOf(page), MockAddress.Served(page.Path("mockUrl").AsText()));

    private static DeclaredAccesses AccessesOf(JsonTree page) => page.Path("security") switch
    {
        { IsArray: true } accesses => DeclaredAccesses.Of([.. accesses.Elements().Select(access => access.AsText())]),
        { IsMissing: true } => DeclaredAccesses.NotServed,
        _ => DeclaredAccesses.Unknown,
    };

    private static DeclaredStatuses ResponsesOf(JsonTree page, ApiName api) => page.Path("responses") switch
    {
        { IsArray: true } responses => new DeclaredStatuses([.. responses.Elements().Select(status => status.AsText())]),
        { IsMissing: true } => throw new DeclaredResponsesNotServedException(api),
        _ => throw new DeclaredResponsesUnknownException(api),
    };
}
