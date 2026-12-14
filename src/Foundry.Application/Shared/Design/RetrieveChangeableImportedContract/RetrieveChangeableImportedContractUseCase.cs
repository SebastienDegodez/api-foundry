using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// Query: the contract of an imported API a generation from scenarios names by its name and version, under the API
/// ownership rule (§11 Isolation): the owner of that API decides before its contract is read, whatever API its text
/// describes (<c>ApiOwnedByAnotherTeam</c>, <c>ApiOwnerUnknown</c>).
/// </summary>
public sealed class RetrieveChangeableImportedContractUseCase(IOwnedApis ownership, IMicrocksContractsGateway microcks)
{
    public ContractDocument Retrieve(TeamSpaceId teamSpaceId, ApiIdentity api)
    {
        ownership.OfImported(api).RequireChangeBy(teamSpaceId, api);
        return ContractDocument.OfImported(api, microcks.ContractOf(api));
    }
}
