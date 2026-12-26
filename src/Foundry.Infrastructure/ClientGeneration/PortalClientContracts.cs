using Foundry.Application.ClientGeneration;
using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.FoundryInstances;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// Adapter of <see cref="IClientContractsGateway"/>: asks the Foundry instance, with the person's identity, for the
/// contract its catalogue serves to them, in force or at the version a lock fixes
/// (<c>GET /api/portal/apis/{name}/client-contract[?version=]</c>, EP-004-S02 Q6, EP-004-S04 Q1), and reads its operations
/// with the published reader of Contract governance: each one with its <c>operationId</c>, if any, its path and its method
/// (EP-004-S04 Q3). To a person of a partner company, whom the portal refuses, it is the contract open to their company
/// (<c>GET /api/partner/apis/{name}/client-contract</c>, EP-006-S10). None when the instance no longer serves that version; any other refusal passes as it is (<see cref="FoundryRefusedException"/>), in the person's language.
/// </summary>
internal sealed class PortalClientContracts(FoundryInstance foundry, IContractOperations reader) : IClientContractsGateway
{
    private const int Forbidden = 403;
    private const string VersionNotServed = "ContractVersionNotServed";

    public async Task<ServedClientContract?> ServedAsync(ApiName api, ApiVersion? version, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        try
        {
            var served = await ContractAsync(api.Value, version?.Value, cancellationToken);
            var content = served.Path("content").AsText();
            return new ServedClientContract(
                new ApiIdentity(new ApiName(served.Path("name").AsText()), new ApiVersion(served.Path("version").AsText())),
                content,
                OperationsOf(reader, content));
        }
        catch (FoundryRefusedException refused) when (refused.Reason == VersionNotServed && version is not null)
        {
            return null;
        }
    }

    /// <summary>
    /// The contract the portal of the platform serves, or, when it refuses the person, the one open to their partner company:
    /// the instance alone knows by their token who they are. Refused by both, a person is answered what the platform said.
    /// </summary>
    private async Task<JsonTree> ContractAsync(string api, string? version, CancellationToken cancellationToken)
    {
        try
        {
            return await foundry.ClientContractAsync(api, version, cancellationToken);
        }
        catch (FoundryRefusedException refused) when (refused.Status == Forbidden)
        {
            try
            {
                return await foundry.PartnerClientContractAsync(api, version, cancellationToken);
            }
            catch (FoundryRefusedException again) when (again.Status == Forbidden)
            {
                throw refused;
            }
        }
    }

    /// <summary>
    /// The operations of a contract text, each with its <c>operationId</c>, if any, and its path and method, read from its key
    /// (<c>POST /payments/{paymentId}/refunds</c>); none when the text is not an OpenAPI 3.x contract.
    /// </summary>
    internal static ClientOperations OperationsOf(IContractOperations reader, string content) =>
        new((reader.Operations(content)?.Operations ?? [])
            .Select(operation => new ClientOperation(operation.Id is { } id ? new ClientOperationId(id) : null, OperationAddress.Of(operation.Key))));
}
