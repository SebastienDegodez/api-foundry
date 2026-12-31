using Foundry.Application.Catalogue.Published;
using Foundry.Application.Design;
using Foundry.Application.Shared;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// The owners of the contracts for the person who sends one: a contract under the name of an API private to teams of which they are none
/// is admitted as under a name no API bears, since any refusal would tell that the API exists (A5.3, NFR-A02).
/// </summary>
internal sealed class ContractOwnersKeepingPrivateApis(IContractOwners owners, IContractReaderGateway reader, ITeamSpaceApis catalogue, IUserAuthorization user) : IContractOwners
{
    public async ValueTask RequireChangeOfAsync(TeamSpaceId teamSpaceId, ContractDocument contract, CancellationToken cancellationToken)
    {
        var sent = (await reader.ExampleContractAsync(contract, cancellationToken)).Api.Name;
        if (!(await catalogue.PrivateToOthersAsync(user.TeamSpaces(), cancellationToken)).Contains(sent))
        {
            await owners.RequireChangeOfAsync(teamSpaceId, contract, cancellationToken);
        }
    }

    public ValueTask<IReadOnlyList<OwnedApi>> ImportedAsync(CancellationToken cancellationToken) => owners.ImportedAsync(cancellationToken);

    public ValueTask<IReadOnlyList<OwnedApi>> ServedAsync(CancellationToken cancellationToken) => owners.ServedAsync(cancellationToken);

    public ValueTask<ApiOwner> OfImportedAsync(ApiIdentity api, CancellationToken cancellationToken) => owners.OfImportedAsync(api, cancellationToken);

    public ValueTask<ApiOwner> OfRepositoryAsync(RepositoryName repository, CancellationToken cancellationToken) => owners.OfRepositoryAsync(repository, cancellationToken);

    public ValueTask<AssignedApis> AssignedAsync(CancellationToken cancellationToken) => owners.AssignedAsync(cancellationToken);
}
