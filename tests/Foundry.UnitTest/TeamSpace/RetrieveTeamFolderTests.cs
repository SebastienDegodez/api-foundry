using Foundry.Application.Shared.TeamContext;
using Foundry.Application.TeamSpace;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.TeamSpace;
using Foundry.UnitTest.TeamContext;
using static Foundry.Application.TeamSpace.TeamFolderOverviewViewModel;
using Foundry.Infrastructure.TeamContext;

namespace Foundry.UnitTest.TeamSpace;

/// <summary>
/// The team folder as the editing page shows it (E5.3): the threshold as written, marked valid or not, and every
/// dictionary listed, even one a generation cannot read or whose text cannot be read, so that it can be fixed.
/// </summary>
public sealed class RetrieveTeamFolderTests
{
    private static readonly TeamSpaceId Team = new("payments-team");

    private readonly Folder folder = new();

    [Fact]
    public async Task GivesTheThresholdTheConfigurationWritesMarkedValid()
    {
        folder.ConfigurationText = "confidenceThreshold: 0.90\n";

        var overview = await Retrieve();

        Assert.Equal(("0.90", true), (overview.ConfidenceThreshold, overview.ConfidenceThresholdValid));
    }

    [Fact]
    public async Task GivesAThresholdThatIsNotOneAsWrittenMarkedNotValid()
    {
        folder.ConfigurationText = "confidenceThreshold: 1.5\n";

        var overview = await Retrieve();

        Assert.Equal(("1.5", false), (overview.ConfidenceThreshold, overview.ConfidenceThresholdValid));
    }

    [Fact]
    public async Task ListsADictionaryAGenerationCannotReadWithNoFieldAndNoValue()
    {
        folder.Texts["pastry-names.csv"] = "\n";

        Assert.Equal([new EditableDictionary("pastry-names.csv", "", 0, "\n")], (await Retrieve()).Dictionaries);
    }

    [Fact]
    public async Task ListsADictionaryWhoseTextIsMissingOrUnreadableWithAnEmptyText()
    {
        folder.Texts["gone.csv"] = null;
        folder.Texts["binary.csv"] = Folder.Unreadable;

        Assert.Equal(
            [new EditableDictionary("binary.csv", "", 0, ""), new EditableDictionary("gone.csv", "", 0, "")],
            (await Retrieve()).Dictionaries);
    }

    private Task<TeamFolderOverviewViewModel> Retrieve() =>
        new RetrieveTeamFolderUseCase(folder, folder,
                new TeamRepositoryReads(AdminBindings.Settings(_ => AllowedRepositories.None()),
                    AdminBindings.Bindings(_ => new BoundRepositories([]))))
            .HandleAsync(new RetrieveTeamFolderQuery(Team), TestContext.Current.CancellationToken);

    /// <summary>
    /// A team folder listing its dictionaries in name order: a text that is blank reads as no dictionary, one marked
    /// <see cref="Unreadable"/> cannot be read at all.
    /// </summary>
    private sealed class Folder : ITeamFolderGateway, ITeamFolderFilesGateway
    {
        public ValueTask<global::Foundry.Domain.SharedKernel.DisabledAlgorithms> DisabledAlgorithmsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(global::Foundry.Domain.SharedKernel.DisabledAlgorithms.None());

        public ValueTask<IReadOnlyList<TeamDictionary>> ReadMemoryAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<TeamDictionary>>([]);

        public const string Unreadable = "\u0000";

        public SortedDictionary<string, string?> Texts { get; } = new(StringComparer.Ordinal);

        public string? ConfigurationText { get; set; }

        public ValueTask<TeamConfiguration> ConfigurationAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Configuration(teamSpaceId));

        public TeamConfiguration Configuration(TeamSpaceId teamSpaceId) =>
            throw new InvalidOperationException("the team folder page reads no team configuration");

        public ValueTask<DictionaryNames> DictionariesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Dictionaries(teamSpaceId));

        public DictionaryNames Dictionaries(TeamSpaceId teamSpaceId) => new(Texts.Keys.Select(name => new DictionaryName(name)));

        public ValueTask<IReadOnlyList<TeamDictionary>> ReadDictionariesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(ReadDictionaries(teamSpaceId));

        public IReadOnlyList<TeamDictionary> ReadDictionaries(TeamSpaceId teamSpaceId) =>
            throw new InvalidOperationException("the team folder page reads each dictionary on its own");

        public ValueTask<string?> DictionaryTextAsync(TeamSpaceId teamSpaceId, DictionaryName dictionary, CancellationToken cancellationToken) =>
            ValueTask.FromResult(DictionaryText(teamSpaceId, dictionary));

        public string? DictionaryText(TeamSpaceId teamSpaceId, DictionaryName dictionary) =>
            Texts[dictionary.Value] == Unreadable ? throw new DictionaryNotReadableException(dictionary) : Texts[dictionary.Value];

        public ValueTask<string?> ConfigurationTextOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(ConfigurationTextOf(teamSpaceId));

        public string? ConfigurationTextOf(TeamSpaceId teamSpaceId) => ConfigurationText;

        public ValueTask<bool> ConfigurationUnreadableAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(ConfigurationUnreadable(teamSpaceId));

        public bool ConfigurationUnreadable(TeamSpaceId teamSpaceId) => false;

        public ValueTask<TeamDictionary> ReadDictionaryAsync(DictionaryName dictionary, string text, CancellationToken cancellationToken) =>
            ValueTask.FromResult(ReadDictionary(dictionary, text));

        public TeamDictionary ReadDictionary(DictionaryName dictionary, string text) =>
            text.Trim().Length == 0 ? throw new DictionaryNotReadableException(dictionary) : new TeamDictionary(dictionary, "name", ["Eclair"]);

        public ValueTask<string?> MemoryTextAsync(TeamSpaceId teamSpaceId, DictionaryName file, CancellationToken cancellationToken) =>
            ValueTask.FromResult(MemoryText(teamSpaceId, file));

        public string? MemoryText(TeamSpaceId teamSpaceId, DictionaryName file) => null;

        public ValueTask<ConfiguredSettings> ReadConfigurationAsync(string text, CancellationToken cancellationToken) =>
            ValueTask.FromResult(ReadConfiguration(text));

        public ConfiguredSettings ReadConfiguration(string text) => ConfiguredSettings.Unread();
    }
}
