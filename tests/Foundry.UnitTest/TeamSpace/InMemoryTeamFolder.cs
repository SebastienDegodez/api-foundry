using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamSpace;

namespace Foundry.UnitTest.TeamSpace;

/// <summary>
/// In-memory team folders of the acceptance tests, one per team space, on one instance. The real file-system
/// folder is proven by the infrastructure and integration tests.
/// </summary>
internal sealed class InMemoryTeamFolder : ITeamFolderGateway
{
    public ValueTask<IReadOnlyList<TeamDictionary>> ReadMemoryAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<TeamDictionary>>([]);

    private static readonly PullRequestLanguage French = new("fr");

    private readonly Dictionary<TeamSpaceId, DisabledAlgorithms> switchedOff = [];
    private readonly Dictionary<TeamSpaceId, TeamConfiguration> configurations = [];
    private readonly Dictionary<TeamSpaceId, List<DictionaryName>> dictionaries = [];
    private readonly Dictionary<TeamSpaceId, List<TeamDictionary>> contents = [];

    /// <summary>A team space whose configuration holds this seed.</summary>
    public void Configure(TeamSpaceId teamSpaceId, string seed) =>
        configurations[teamSpaceId] = new TeamConfiguration(new Seed(seed), French);

    /// <summary>A team space whose configuration holds this seed and examples mode.</summary>
    public void Configure(TeamSpaceId teamSpaceId, string seed, ExamplesMode examples) =>
        configurations[teamSpaceId] = new TeamConfiguration(new Seed(seed), French, examples);

    /// <summary>A team space whose configuration holds no seed.</summary>
    public void ConfigureWithoutSeed(TeamSpaceId teamSpaceId) =>
        configurations[teamSpaceId] = new TeamConfiguration((Seed?)null, French);

    /// <summary>The team space's configuration switches these algorithms off (E1.12).</summary>
    public void SwitchOff(TeamSpaceId teamSpaceId, params string[] algorithms) =>
        switchedOff[teamSpaceId] = Foundry.Domain.SharedKernel.DisabledAlgorithms.Of(algorithms);

    /// <summary>A dictionary of the team space targeting this field with these values.</summary>
    public void AddDictionary(TeamSpaceId teamSpaceId, string name, string field, IReadOnlyList<string> values)
    {
        AddDictionary(teamSpaceId, new DictionaryName(name));
        if (!contents.TryGetValue(teamSpaceId, out var files))
        {
            files = contents[teamSpaceId] = [];
        }
        files.Add(new TeamDictionary(new DictionaryName(name), field, values));
    }

    /// <summary>The team changes one value of a dictionary in its repository.</summary>
    public void ReplaceDictionaryValue(TeamSpaceId teamSpaceId, string name, string before, string after)
    {
        var dictionaryName = new DictionaryName(name);
        var files = contents[teamSpaceId];
        for (var index = 0; index < files.Count; index++)
        {
            var dictionary = files[index];
            files[index] = dictionary.Name == dictionaryName
                ? new TeamDictionary(dictionary.Name, dictionary.Field, dictionary.Values.Select(value => value == before ? after : value))
                : dictionary;
        }
    }

    public void AddDictionary(TeamSpaceId teamSpaceId, DictionaryName name)
    {
        if (!dictionaries.TryGetValue(teamSpaceId, out var names))
        {
            names = dictionaries[teamSpaceId] = [];
        }
        names.Add(name);
    }

    public void OpenSpace(TeamSpaceId teamSpaceId) => dictionaries.TryAdd(teamSpaceId, []);

    public ValueTask<TeamConfiguration> ConfigurationAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Configuration(teamSpaceId));

    public TeamConfiguration Configuration(TeamSpaceId teamSpaceId) =>
        configurations.GetValueOrDefault(teamSpaceId) ?? new TeamConfiguration((Seed?)null, French);

    public ValueTask<IReadOnlyList<TeamDictionary>> ReadDictionariesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(ReadDictionaries(teamSpaceId));

    public IReadOnlyList<TeamDictionary> ReadDictionaries(TeamSpaceId teamSpaceId) =>
        [.. contents.GetValueOrDefault(teamSpaceId) ?? []];

    public ValueTask<global::Foundry.Domain.SharedKernel.DisabledAlgorithms> DisabledAlgorithmsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(DisabledAlgorithms(teamSpaceId));

    public DisabledAlgorithms DisabledAlgorithms(TeamSpaceId teamSpaceId) =>
        switchedOff.GetValueOrDefault(teamSpaceId) ?? Foundry.Domain.SharedKernel.DisabledAlgorithms.None();

    public ValueTask<DictionaryNames> DictionariesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Dictionaries(teamSpaceId));

    public DictionaryNames Dictionaries(TeamSpaceId teamSpaceId) =>
        dictionaries.TryGetValue(teamSpaceId, out var names) ? new DictionaryNames(names) : DictionaryNames.None;
}
