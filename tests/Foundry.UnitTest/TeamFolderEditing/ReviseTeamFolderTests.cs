using Foundry.Application.Proposal;
using Foundry.Infrastructure.Proposal;
using Foundry.Infrastructure.TeamContext;
using Foundry.Application.TeamSpace.Published;
using Foundry.Application.TeamSpace;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.UnitTest.SpaceSettings;

namespace Foundry.UnitTest.TeamFolderEditing;

public sealed class ReviseTeamFolderTests
{
    private static readonly TeamSpaceId Team = new("payments-team");

    private readonly InMemoryTeamFolderTexts folder = new();
    private readonly ITeamFolderRevisionSources revise;

    public ReviseTeamFolderTests()
    {
        revise = TeamFolderReads.Of(folder);
    }

    // A revised file is read back as a generation reads it before anything is prepared
    [Fact]
    public async Task AnEditedDictionaryAGenerationCouldNotReadIsRefused()
    {
        ReadBack files = new(text => throw new InvalidOperationException("no configuration is read"));
        files.Dictionaries["pastry-names.csv"] = "name\nEclair\n";

        await Assert.ThrowsAsync<DictionaryNotReadableException>(
            () => TeamFolderRevisions.DictionaryAsync(DictionaryReads.Of(TeamFolderReads.Of(files)), Team, "pastry-names.csv", "name\nEclair\nParis-Brest\n", TestContext.Current.CancellationToken).AsTask());
    }

    [Fact]
    public async Task AValueAddedToADictionaryAGenerationCouldNotReadIsRefused()
    {
        ReadBack files = new(text => throw new InvalidOperationException("no configuration is read"));
        files.Dictionaries["pastry-names.csv"] = "name\nEclair\n";

        await Assert.ThrowsAsync<DictionaryNotReadableException>(
            () => TeamFolderRevisions.DictionaryValueAsync(DictionaryReads.Of(TeamFolderReads.Of(files)), Team, "pastry-names.csv", "Paris-Brest", TestContext.Current.CancellationToken).AsTask());
    }

    [Fact]
    public async Task AMemoryFileAGenerationCouldNotReadIsRefusedNamingIt()
    {
        ReadBack files = new(text => throw new InvalidOperationException("no configuration is read"));
        LearnedValue customer = LearnedValue.Named("customer.id", "CUS-20931")!;
        ITeamFolderRevisionSources memory = new TeamFolderRevisionSources(new TeamSpaceFolderTexts(files), new TeamSpaceMemory(folder, new Remembered(new TeamMemory(
            [MemoryEntry.Confirmed(customer, "p1"), MemoryEntry.Confirmed(customer, "p2"), MemoryEntry.Confirmed(customer, "p3")]))));

        var refused = await Assert.ThrowsAsync<MemoryFileNotReadableException>(
            () => TeamFolderRevisions.MemoryAsync(MemoryReads.Of(memory), Team, "customer.id", "CUS-20931", TestContext.Current.CancellationToken).AsTask());

        Assert.Equal(new MemoryFiles([]).NewFileFor(customer.Field), refused.Name);
    }

    [Fact]
    public async Task ASettingReadBackOtherThanIntendedIsNotEditable()
    {
        ConfiguredSettings before = new(true, "fr", "14", 14);

        await Assert.ThrowsAsync<ConfigurationNotEditableException>(() => SpaceSettings(before, new ConfiguredSettings(true, "fr", "14", 14)).AsTask());
        await Assert.ThrowsAsync<ConfigurationNotEditableException>(() => SpaceSettings(before, new ConfiguredSettings(false, "en", "14", 14)).AsTask());
        await Assert.ThrowsAsync<ConfigurationNotEditableException>(() => SpaceSettings(before, new ConfiguredSettings(true, "en", "7", 7)).AsTask());
        Assert.Equal(".foundry/config.yaml", (await SpaceSettings(before, new ConfiguredSettings(true, "en", "14", 14))).Path);
    }

    /// <summary>The language revised to <c>en</c>, the configuration read back as <paramref name="after"/>.</summary>
    private static ValueTask<TeamFolderRevision> SpaceSettings(ConfiguredSettings before, ConfiguredSettings after)
    {
        const string Current = "prLanguage: fr\ntraffic:\n  retentionDays: 14\n";
        ReadBack files = new(text => text == Current ? before : after);
        files.Configuration = Current;
        return TeamFolderRevisions.SpaceSettingsAsync(ConfigurationReads.Of(TeamFolderReads.Of(files)), Team, "en", null, TestContext.Current.CancellationToken);
    }

    /// <summary>A team folder whose reader refuses every dictionary and reads a configuration as it is told.</summary>
    private sealed class ReadBack(Func<string, ConfiguredSettings> read) : ITeamFolderFilesGateway
    {
        public Dictionary<string, string> Dictionaries { get; } = [];

        public string? Configuration { get; set; }

        public ValueTask<string?> DictionaryTextAsync(TeamSpaceId teamSpaceId, DictionaryName dictionary, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Dictionaries.GetValueOrDefault(dictionary.Value));

        public ValueTask<string?> ConfigurationTextOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Configuration);

        public ValueTask<bool> ConfigurationUnreadableAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult<bool>(false);

        public ValueTask<TeamDictionary> ReadDictionaryAsync(DictionaryName dictionary, string text, CancellationToken cancellationToken) =>
            throw new DictionaryNotReadableException(dictionary);

        public ValueTask<string?> MemoryTextAsync(TeamSpaceId teamSpaceId, DictionaryName file, CancellationToken cancellationToken) =>
            ValueTask.FromResult<string?>(null);

        public ValueTask<ConfiguredSettings> ReadConfigurationAsync(string text, CancellationToken cancellationToken) =>
            ValueTask.FromResult(read(text));
    }

    private sealed class Remembered(TeamMemory memory) : IMemoryJournalGateway
    {

        public ValueTask RecordAsync(TeamSpaceId teamSpaceId, MemoryEntry entry, string author, CancellationToken cancellationToken)
        {
            throw new InvalidOperationException("nothing is recorded");
        }

        public ValueTask<TeamMemory> MemoryAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => ValueTask.FromResult(memory);
    }
}
