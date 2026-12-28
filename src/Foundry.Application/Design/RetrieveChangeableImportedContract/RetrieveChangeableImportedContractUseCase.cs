using Foundry.Application.Shared;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Query: the contract of an imported API a generation from scenarios names by its name and version, under the API
/// ownership rule (§11 Isolation): the owner of that API decides before its contract is read, whatever API its text
/// describes (<c>ApiOwnedByAnotherTeam</c>, <c>ApiOwnerUnknown</c>).
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class RetrieveChangeableImportedContractUseCase(IOwnedApis ownership, IMicrocksContractsGateway microcks, IUserAuthorization user)
{
    public async ValueTask<ContractDocument> RetrieveAsync(TeamSpaceId teamSpaceId, ApiIdentity api, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(teamSpaceId);
        (await ownership.OfImportedAsync(api, cancellationToken)).RequireChangeBy(teamSpaceId, api);
        return ContractDocument.OfImported(api, await microcks.ContractOfAsync(api, cancellationToken));
    }
}
