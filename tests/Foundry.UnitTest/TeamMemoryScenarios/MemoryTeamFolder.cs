using System.Text;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.TeamSpace;

namespace Foundry.UnitTest.TeamMemoryScenarios;

/// <summary>
/// In-memory team folders of the team memory scenarios: a seed, and the texts of the files of <c>.foundry/memory/</c>, read
/// as a YAML key followed by its list items. The YAML reader of the files on disk is proven by the infrastructure tests.
/// Port of MemoryTeamFolder.java.
/// </summary>
internal sealed class MemoryTeamFolder : ITeamFolderGateway, ITeamFolderFilesGateway
{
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

    public TeamConfiguration Configuration(TeamSpaceId teamSpaceId) => new(new Seed("4211"), new PullRequestLanguage("fr"));

    public DictionaryNames Dictionaries(TeamSpaceId teamSpaceId) => new([]);

    public IReadOnlyList<TeamDictionary> ReadDictionaries(TeamSpaceId teamSpaceId) => [];

    public IReadOnlyList<TeamDictionary> ReadMemory(TeamSpaceId teamSpaceId) =>
        [.. Files(teamSpaceId).Select(file => ReadDictionary(new DictionaryName(file.Key), file.Value))];

    public string? DictionaryText(TeamSpaceId teamSpaceId, DictionaryName dictionary) => null;

    public string? ConfigurationTextOf(TeamSpaceId teamSpaceId) => null;

    public string? MemoryText(TeamSpaceId teamSpaceId, DictionaryName file) => Files(teamSpaceId).GetValueOrDefault(file.Value);

    public TeamDictionary ReadDictionary(DictionaryName dictionary, string text)
    {
        var lines = PlainText.Lines(text).Where(line => !PlainText.IsBlank(line)).ToList();
        if (lines.Count == 0 || !lines[0].EndsWith(':')
            || !lines[1..].All(line => PlainText.Strip(line).StartsWith("- ", StringComparison.Ordinal)))
        {
            throw new DictionaryNotReadableException(dictionary);
        }

        var field = lines[0][..^1];
        return new TeamDictionary(dictionary, field, lines[1..].Select(line => PlainText.Strip(PlainText.Strip(line)[2..])));
    }

    private IReadOnlyDictionary<string, string> Files(TeamSpaceId teamSpaceId) =>
        memory.TryGetValue(teamSpaceId, out var files) ? files : new Dictionary<string, string>();

    /// <summary>The Java default: a configuration this double holds is never unreadable.</summary>
    public bool ConfigurationUnreadable(TeamSpaceId teamSpaceId) => false;

    /// <summary>The Java default: the settings are not read.</summary>
    public ConfiguredSettings ReadConfiguration(string text) => ConfiguredSettings.Unread();
}
