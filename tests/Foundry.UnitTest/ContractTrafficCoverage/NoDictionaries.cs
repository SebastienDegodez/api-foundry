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
    public ValueTask<global::Foundry.Domain.SharedKernel.DisabledAlgorithms> DisabledAlgorithmsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(global::Foundry.Domain.SharedKernel.DisabledAlgorithms.None());

    public ValueTask<IReadOnlyList<TeamDictionary>> ReadMemoryAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<TeamDictionary>>([]);

    public ValueTask<TeamConfiguration> ConfigurationAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Configuration(teamSpaceId));

    public TeamConfiguration Configuration(TeamSpaceId teamSpaceId) =>
        throw new NotSupportedException("the coverage never reads the team configuration");

    public ValueTask<DictionaryNames> DictionariesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Dictionaries(teamSpaceId));

    public DictionaryNames Dictionaries(TeamSpaceId teamSpaceId) => DictionaryNames.None;

    public ValueTask<IReadOnlyList<TeamDictionary>> ReadDictionariesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(ReadDictionaries(teamSpaceId));

    public IReadOnlyList<TeamDictionary> ReadDictionaries(TeamSpaceId teamSpaceId) => [];
}
