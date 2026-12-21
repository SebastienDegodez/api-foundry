using Foundry.Application.ClientGeneration;
using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.FoundryInstances;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// Adapter of <see cref="IClientContractsGateway"/>: asks the Foundry instance, with the person's identity, for the
/// contract its catalogue serves to them, in force or at the version a lock fixes
/// (<c>GET /api/portal/apis/{name}/client-contract[?version=]</c>, EP-004-S02 Q6, EP-004-S04 Q1), and reads its operations
/// with the published reader of Contract governance: each one that has an <c>operationId</c>, with its path and method
/// (EP-004-S04 Q3). The instance no longer serving that version is <see cref="LockedVersionNotServedException"/>; any other
/// refusal passes as it is (<see cref="FoundryRefusedException"/>), in the person's language.
/// </summary>
internal sealed class PortalClientContracts(FoundryInstance foundry, IContractOperations reader) : IClientContractsGateway
{
    private const string VersionNotServed = "ContractVersionNotServed";

    public async Task<ServedClientContract> ServedAsync(ApiName api, ApiVersion? version, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        try
        {
            var served = await foundry.ClientContractAsync(api.Value, version?.Value, cancellationToken);
            var content = served.Path("content").AsText();
            return new ServedClientContract(
                new ApiIdentity(new ApiName(served.Path("name").AsText()), new ApiVersion(served.Path("version").AsText())),
                content,
                OperationsOf(reader, content));
        }
        catch (FoundryRefusedException refused) when (refused.Reason == VersionNotServed && version is not null)
        {
            throw new LockedVersionNotServedException(new ApiIdentity(api, version));
        }
    }

    /// <summary>
    /// The operations of a contract text that carry an <c>operationId</c>, each with its path and method, read from its key
    /// (<c>POST /payments/{paymentId}/refunds</c>); none when the text is not an OpenAPI 3.x contract.
    /// </summary>
    internal static ClientOperations OperationsOf(IContractOperations reader, string content) =>
        new((reader.Operations(content)?.Operations ?? [])
            .Where(operation => operation.Id is not null)
            .Select(operation => (operation.Id!, Key: operation.Key.Split(' ', 2)))
            .Where(operation => operation.Key.Length == 2)
            .Select(operation => new ClientOperation(operation.Item1, operation.Key[1], operation.Key[0])));
}
