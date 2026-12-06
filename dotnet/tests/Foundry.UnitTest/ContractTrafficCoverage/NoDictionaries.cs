using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.TeamSpace;

namespace Foundry.UnitTest.ContractTrafficCoverage;

/// <summary>
/// A team folder without dictionary: the path patterns are named after the contracts and the segment before each value.
/// The team folder is proven by the infrastructure tests.
/// </summary>
internal sealed class NoDictionaries : ITeamFolderGateway
{
    public TeamConfiguration Configuration(TeamSpaceId teamSpaceId) =>
        throw new NotSupportedException("the coverage never reads the team configuration");

    public DictionaryNames Dictionaries(TeamSpaceId teamSpaceId) => DictionaryNames.None;

    public IReadOnlyList<TeamDictionary> ReadDictionaries(TeamSpaceId teamSpaceId) => [];
}
