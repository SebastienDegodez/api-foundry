using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// Whether a team space may propose examples of a contract it brings itself (an uploaded file, a contract with its Gherkin
/// scenarios), under the API ownership rule (§11 Isolation): when Microcks holds the API the contract describes, only a
/// team its owner admits proposes them (<c>ApiOwnedByAnotherTeam</c>). An API Microcks does not hold is the team's own
/// file. A Microcks that does not answer does not stop a file from being proposed: Foundry also works without Microcks
/// (E1.1), and the pull request of the proposal is checked against the owner of its repository anyway.
/// </summary>
public sealed class ApiChangeRights(ApiOwnership ownership, IContractReaderGateway reader)
{
    public void RequireChangeOf(TeamSpaceId teamSpaceId, ContractDocument contract)
    {
        var api = reader.Read(contract).Api;
        KnownOwner(api)?.RequireChangeBy(teamSpaceId, api);
    }

    private ApiOwner? KnownOwner(ApiIdentity api)
    {
        try
        {
            return ownership.OfImported(api);
        }
        catch (Exception unknown) when (unknown is ImportedApiNotFoundException or MicrocksUnavailableException)
        // Stryker disable once Block : Stryker ends the mutated method with return default, the null this block returns
        {
            return null;
        }
    }
}
