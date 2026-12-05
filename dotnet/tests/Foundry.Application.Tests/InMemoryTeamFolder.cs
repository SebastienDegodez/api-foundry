using Foundry.Application.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.Tests;

/// <summary>
/// In-memory team folders of the acceptance tests, one per team space, on one instance. The real file-system
/// folder is proven by the infrastructure and integration tests.
/// </summary>
internal sealed class InMemoryTeamFolder : ITeamFolder
{
    private readonly Dictionary<TeamSpaceId, List<DictionaryName>> dictionaries = [];

    public void AddDictionary(TeamSpaceId teamSpaceId, DictionaryName name)
    {
        if (!dictionaries.TryGetValue(teamSpaceId, out var names))
        {
            names = dictionaries[teamSpaceId] = [];
        }
        names.Add(name);
    }

    public void OpenSpace(TeamSpaceId teamSpaceId) => dictionaries.TryAdd(teamSpaceId, []);

    public DictionaryNames Dictionaries(TeamSpaceId teamSpaceId) =>
        dictionaries.TryGetValue(teamSpaceId, out var names) ? new DictionaryNames(names) : DictionaryNames.None;
}
