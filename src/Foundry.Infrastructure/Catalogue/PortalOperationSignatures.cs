using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.FoundryInstances;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IOperationSignaturesGateway"/> (FR-501): asks the Foundry instance, with the person's identity, for the
/// page of the API (<c>GET /api/portal/apis/{name}/operations</c>), and reads its owner, its protocol and its operations with
/// the fields of their requests. An instance older than these fields is <see cref="OperationFieldsNotServedException"/>; any
/// refusal of the instance passes as it is (<see cref="FoundryRefusedException"/>).
/// </summary>
internal sealed class PortalOperationSignatures(FoundryInstance foundry) : IOperationSignaturesGateway
{
    public async Task<ServedSignatures> ServedAsync(ApiName api, CancellationToken cancellationToken)
    {
        var page = PortalPages.ApiPage(await foundry.ApiOperationsAsync(api.Value, cancellationToken));
        return new ServedSignatures(
            new ApiVersion(page.Path("version").AsText()),
            new CataloguedApi(PortalPages.OwnerOf(page), new ApiProtocol(page.Path("protocol").AsText())),
            [.. page.Path("operations").Elements().Select(operation => Signature(operation, api))]);
    }

    private static GroupedSignature Signature(JsonTree operation, ApiName api) =>
        operation.Path("fields") is { IsArray: true } fields
            ? new GroupedSignature(
                operation.Path("group").AsText(string.Empty) is { Length: > 0 } group ? group : null,
                new OperationSignature(PortalPages.NameOf(operation), PortalPages.FieldsOf(fields)))
            : throw new OperationFieldsNotServedException(api);
}
