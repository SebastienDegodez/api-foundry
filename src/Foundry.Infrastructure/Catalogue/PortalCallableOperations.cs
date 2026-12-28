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
        var (page, name) = await PortalPages.OperationPageAsync(foundry, api, operation, cancellationToken);
        var served = page.Path("operation");
        return new ServedOperation(
            PortalPages.CallableApiOf(page),
            new CallableOperation(name, new CallableContract(PortalPages.FieldsOf(served.Path("fields")), ResponsesOf(served, api))))
        { Accesses = AccessesOf(served) };
    }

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
