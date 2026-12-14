using System.Text;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.TeamSpace;

namespace Foundry.UnitTest.TeamMemoryScenarios;

/// <summary>
/// In-memory team folders of the team memory scenarios: a seed, and the texts of the files of <c>.foundry/memory/</c>, read
/// as a YAML key followed by its list items. The YAML reader of the files on disk is proven by the infrastructure tests.
/// </summary>
internal sealed class MemoryTeamFolder : ITeamFolderGateway, ITeamFolderFilesGateway
{
    public ValueTask<global::Foundry.Domain.SharedKernel.DisabledAlgorithms> DisabledAlgorithmsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(global::Foundry.Domain.SharedKernel.DisabledAlgorithms.None());

    private readonly Dictionary<TeamSpaceId, SortedDictionary<string, string>> memory = [];

    /// <summary>A memory file of the team space holding this field and these values.</summary>
    public void Store(TeamSpaceId teamSpaceId, string file, string field, IReadOnlyList<string> values)
    {
        var text = new StringBuilder(field).Append(":\n");
        foreach (var value in values)
        {
            text.Append("  - ").Append(value).Append('\n');
        }

        if (!memory.TryGetValue(teamSpaceId, out var files))
        {
            files = memory[teamSpaceId] = new SortedDictionary<string, string>(StringComparer.Ordinal);
        }

        files[file] = text.ToString();
    }

    public ValueTask<TeamConfiguration> ConfigurationAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Configuration(teamSpaceId));

    public TeamConfiguration Configuration(TeamSpaceId teamSpaceId) => new(new Seed("4211"), new PullRequestLanguage("fr"));

    public ValueTask<DictionaryNames> DictionariesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Dictionaries(teamSpaceId));

    public DictionaryNames Dictionaries(TeamSpaceId teamSpaceId) => new([]);

    public ValueTask<IReadOnlyList<TeamDictionary>> ReadDictionariesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(ReadDictionaries(teamSpaceId));

    public IReadOnlyList<TeamDictionary> ReadDictionaries(TeamSpaceId teamSpaceId) => [];

    public ValueTask<IReadOnlyList<TeamDictionary>> ReadMemoryAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(ReadMemory(teamSpaceId));

    public IReadOnlyList<TeamDictionary> ReadMemory(TeamSpaceId teamSpaceId) =>
        [.. Files(teamSpaceId).Select(file => ReadDictionary(new DictionaryName(file.Key), file.Value))];

    public ValueTask<string?> DictionaryTextAsync(TeamSpaceId teamSpaceId, DictionaryName dictionary, CancellationToken cancellationToken) =>
        ValueTask.FromResult(DictionaryText(teamSpaceId, dictionary));

    public string? DictionaryText(TeamSpaceId teamSpaceId, DictionaryName dictionary) => null;

    public ValueTask<string?> ConfigurationTextOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(ConfigurationTextOf(teamSpaceId));

    public string? ConfigurationTextOf(TeamSpaceId teamSpaceId) => null;

    public ValueTask<string?> MemoryTextAsync(TeamSpaceId teamSpaceId, DictionaryName file, CancellationToken cancellationToken) =>
        ValueTask.FromResult(MemoryText(teamSpaceId, file));

    public string? MemoryText(TeamSpaceId teamSpaceId, DictionaryName file) => Files(teamSpaceId).GetValueOrDefault(file.Value);

    public ValueTask<TeamDictionary> ReadDictionaryAsync(DictionaryName dictionary, string text, CancellationToken cancellationToken) =>
        ValueTask.FromResult(ReadDictionary(dictionary, text));

    public TeamDictionary ReadDictionary(DictionaryName dictionary, string text)
    {
        var lines = PlainText.Lines(text).Where(line => !string.IsNullOrWhiteSpace(line)).ToList();
        if (lines.Count == 0 || !lines[0].EndsWith(':')
            || !lines[1..].All(line => line.Trim().StartsWith("- ", StringComparison.Ordinal)))
        {
            throw new DictionaryNotReadableException(dictionary);
        }

        var field = lines[0][..^1];
        return new TeamDictionary(dictionary, field, lines[1..].Select(line => (line.Trim()[2..]).Trim()));
    }

    private IReadOnlyDictionary<string, string> Files(TeamSpaceId teamSpaceId) =>
        memory.TryGetValue(teamSpaceId, out var files) ? files : new Dictionary<string, string>();

    /// <summary>A configuration this double holds is never unreadable.</summary>
    public ValueTask<bool> ConfigurationUnreadableAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(ConfigurationUnreadable(teamSpaceId));

    public bool ConfigurationUnreadable(TeamSpaceId teamSpaceId) => false;

    /// <summary>The settings are not read.</summary>
    public ValueTask<ConfiguredSettings> ReadConfigurationAsync(string text, CancellationToken cancellationToken) =>
        ValueTask.FromResult(ReadConfiguration(text));

    public ConfiguredSettings ReadConfiguration(string text) => ConfiguredSettings.Unread();
}
