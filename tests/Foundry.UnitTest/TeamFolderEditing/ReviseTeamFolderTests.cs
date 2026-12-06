using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.TeamSpace;
using Foundry.UnitTest.SpaceSettings;

namespace Foundry.UnitTest.TeamFolderEditing;

/// <summary>Port of ReviseTeamFolderTest.java.</summary>
public sealed class ReviseTeamFolderTests
{
    private static readonly TeamSpaceId Team = new("payments-team");

    private readonly InMemoryTeamFolderTexts folder = new();
    private readonly ReviseTeamFolder revise;

    public ReviseTeamFolderTests()
    {
        revise = new ReviseTeamFolder(folder);
    }

    // The web page sends \n endings: a CRLF dictionary keeps its own
    [Fact]
    public void WritesAnEditedDictionaryWithTheLineEndingsOfItsFile()
    {
        folder.Dictionary(Team, "pastry-names.csv", "name\r\nEclair\r\n");

        var revision = revise.Dictionary(Team, "pastry-names.csv", "name\nEclair\nParis-Brest\n");

        Assert.Equal("name\r\nEclair\r\nParis-Brest\r\n", revision.Revised);
        Assert.Equal("name\r\nEclair\r\n", revision.Current);
    }

    [Fact]
    public void ABlankDictionaryNameIsADictionaryNotFound()
    {
        var refused = Assert.Throws<DictionaryNotFoundException>(() => revise.Dictionary(Team, " ", "name\nEclair\n"));

        Assert.Equal(" ", refused.Name);
    }

    [Fact]
    public void ADictionaryTheTeamSpaceDoesNotHaveIsNotFound() =>
        Assert.Equal("iban-fr.csv",
            Assert.Throws<DictionaryNotFoundException>(() => revise.Dictionary(Team, "iban-fr.csv", "payment.iban\nFR76\n")).Name);

    // Revising an empty text would replace the whole file
    [Fact]
    public void AThresholdIsNotRevisedWithoutAConfigurationOfTheTeamSpace() =>
        Assert.Throws<ConfigurationNotFoundException>(() => revise.ConfidenceThreshold(Team, "0.90"));

    // A revised file is read back as a generation reads it before anything is prepared
    [Fact]
    public void AnEditedDictionaryAGenerationCouldNotReadIsRefused()
    {
        ReadBack files = new(text => throw new InvalidOperationException("no configuration is read"));
        files.Dictionaries["pastry-names.csv"] = "name\nEclair\n";

        Assert.Throws<DictionaryNotReadableException>(
            () => new ReviseTeamFolder(files).Dictionary(Team, "pastry-names.csv", "name\nEclair\nParis-Brest\n"));
    }

    [Fact]
    public void AValueAddedToADictionaryAGenerationCouldNotReadIsRefused()
    {
        ReadBack files = new(text => throw new InvalidOperationException("no configuration is read"));
        files.Dictionaries["pastry-names.csv"] = "name\nEclair\n";

        Assert.Throws<DictionaryNotReadableException>(
            () => new ReviseTeamFolder(files).DictionaryValue(Team, "pastry-names.csv", "Paris-Brest"));
    }

    [Fact]
    public void AValueIsAddedToNoDictionaryNamedBlankOrNone()
    {
        Assert.Equal("null", Assert.Throws<DictionaryNotFoundException>(() => revise.DictionaryValue(Team, null, "Eclair")).Name);
        Assert.Equal(" ", Assert.Throws<DictionaryNotFoundException>(() => revise.DictionaryValue(Team, " ", "Eclair")).Name);
    }

    [Fact]
    public void AMemoryFileAGenerationCouldNotReadIsRefusedNamingIt()
    {
        ReadBack files = new(text => throw new InvalidOperationException("no configuration is read"));
        LearnedValue customer = LearnedValue.Named("customer.id", "CUS-20931")!;
        ReviseTeamFolder memory = new(files, folder, new Remembered(new TeamMemory(
            [MemoryEntry.Confirmed(customer, "p1"), MemoryEntry.Confirmed(customer, "p2"), MemoryEntry.Confirmed(customer, "p3")])));

        var refused = Assert.Throws<MemoryFileNotReadableException>(() => memory.Memory(Team, "customer.id", "CUS-20931"));

        Assert.Equal(new MemoryFiles([]).NewFileFor(customer.Field), refused.Name);
    }

    // A setting left out keeps its line, and is read back as it was
    [Fact]
    public void ALanguageAloneIsRevisedTheRetentionKeptAsWritten()
    {
        InMemorySpaceFolder space = new();
        space.Configure(Team, "prLanguage: fr\ntraffic:\n  retentionDays: 14\n");

        var revision = new ReviseTeamFolder(space).SpaceSettings(Team, "en", null);

        Assert.Equal("prLanguage: en\ntraffic:\n  retentionDays: 14\n", revision.Revised);
    }

    [Fact]
    public void ASettingReadBackOtherThanIntendedIsNotEditable()
    {
        ConfiguredSettings before = new(true, "fr", "14", 14);

        Assert.Throws<ConfigurationNotEditableException>(() => SpaceSettings(before, new ConfiguredSettings(true, "fr", "14", 14)));
        Assert.Throws<ConfigurationNotEditableException>(() => SpaceSettings(before, new ConfiguredSettings(false, "en", "14", 14)));
        Assert.Throws<ConfigurationNotEditableException>(() => SpaceSettings(before, new ConfiguredSettings(true, "en", "7", 7)));
        Assert.Equal(".foundry/config.yaml", SpaceSettings(before, new ConfiguredSettings(true, "en", "14", 14)).Path);
    }

    /// <summary>The language revised to <c>en</c>, the configuration read back as <paramref name="after"/>.</summary>
    private static TeamFolderRevision SpaceSettings(ConfiguredSettings before, ConfiguredSettings after)
    {
        const string Current = "prLanguage: fr\ntraffic:\n  retentionDays: 14\n";
        ReadBack files = new(text => text == Current ? before : after);
        files.Configuration = Current;
        return new ReviseTeamFolder(files).SpaceSettings(Team, "en", null);
    }

    /// <summary>A team folder whose reader refuses every dictionary and reads a configuration as it is told.</summary>
    private sealed class ReadBack(Func<string, ConfiguredSettings> read) : ITeamFolderFilesGateway
    {
        public Dictionary<string, string> Dictionaries { get; } = [];

        public string? Configuration { get; set; }

        public string? DictionaryText(TeamSpaceId teamSpaceId, DictionaryName dictionary) => Dictionaries.GetValueOrDefault(dictionary.Value);

        public string? ConfigurationTextOf(TeamSpaceId teamSpaceId) => Configuration;

        public bool ConfigurationUnreadable(TeamSpaceId teamSpaceId) => false;

        public TeamDictionary ReadDictionary(DictionaryName dictionary, string text) => throw new DictionaryNotReadableException(dictionary);

        public string? MemoryText(TeamSpaceId teamSpaceId, DictionaryName file) => null;

        public ConfiguredSettings ReadConfiguration(string text) => read(text);
    }

    private sealed class Remembered(TeamMemory memory) : IMemoryJournalGateway
    {
        public void Record(TeamSpaceId teamSpaceId, MemoryEntry entry, string author) =>
            throw new InvalidOperationException("nothing is recorded");

        public TeamMemory Memory(TeamSpaceId teamSpaceId) => memory;
    }
}
