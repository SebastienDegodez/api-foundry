using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Infrastructure.Pending;

/// <summary>
/// The first launches as the contract sources read them while the first-launch journal (Java's <c>FileSystemTeamSetups</c>)
/// is a placeholder: the repository a team declared its contracts in cannot be read, so the repository source reads as
/// unreachable (<see cref="RepositoryUnavailableException"/>): the traffic routes list <c>git</c> among the sources that
/// did not answer instead of failing whole, and never take a team for one that declared no repository. Once the journal
/// is ported, it answers through here unchanged.
/// </summary>
public sealed class UnreadContractDeclarations(ITeamSetupsGateway setups) : ITeamSetupsGateway
{
    public SetupState State(TeamSpaceId teamSpaceId) => setups.State(teamSpaceId);

    public TeamSetup? Setup(TeamSpaceId teamSpaceId)
    {
        try
        {
            return setups.Setup(teamSpaceId);
        }
        catch (AdapterNotPortedException notPorted)
        {
            throw new RepositoryUnavailableException(Forge.GitHub, notPorted);
        }
    }

    public void Record(TeamSpaceId teamSpaceId, TeamSetup setup) => setups.Record(teamSpaceId, setup);
}
