using Foundry.Application.Proposal;
using Foundry.Infrastructure.Proposal;
using Foundry.Application.TeamSpace;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.TeamContext;
using Foundry.UnitTest.SpaceSettings;
using Foundry.UnitTest.TeamMemoryScenarios;

namespace Foundry.UnitTest.TeamFolderEditing;

/// <summary>
/// The revisions of a team folder and the reads they await, awaited with a token.
/// </summary>
public sealed class ReviseTeamFolderAsyncTests
{
    private static readonly TeamSpaceId Team = new("payments-team");

    private readonly InMemoryTeamFolderTexts folder = new();
    private readonly RecordedMemoryJournal journal = new();
    private readonly TeamFolderRevisionSources revise;

    public ReviseTeamFolderAsyncTests()
    {
        revise = new TeamFolderRevisionSources(new TeamSpaceFolderTexts(folder), new TeamSpaceMemory(folder, journal));
    }

    [Fact]
    public async Task TheSourcesReadTheTextsOfTheFolderAndTheMemoryOfTheJournal()
    {
        var token = TestContext.Current.CancellationToken;
        var name = new DictionaryName("pastry-names.csv");
        folder.Dictionary(Team, name.Value, "name\nEclair\n");
        folder.Configure(Team, "prLanguage: fr\n");
        var learned = LearnedValue.Named("customer.id", "CUS-20931")!;
        await journal.RecordAsync(Team, MemoryEntry.Confirmed(learned, "p1"), "claire", token);

        Assert.Equal("name\nEclair\n", await revise.DictionaryTextAsync(Team, name, token));
        Assert.Equal("prLanguage: fr\n", await revise.ConfigurationTextOfAsync(Team, token));
        Assert.Null(await revise.MemoryTextAsync(Team, name, token));
        Assert.NotNull(await revise.ReadConfigurationAsync("prLanguage: fr\n", token));
        Assert.Equal(["Eclair"], (await revise.ReadDictionaryAsync(name, "name\nEclair\n", token)).Values);
        Assert.Empty(await revise.ReadMemoryAsync(Team, token));
        Assert.NotNull(await revise.MemoryAsync(Team, token));
    }

    [Fact]
    public async Task AnEditedDictionaryIsWrittenWithTheLineEndingsOfItsFile()
    {
        folder.Dictionary(Team, "pastry-names.csv", "name\r\nEclair\r\n");

        var revision = await TeamFolderRevisions.DictionaryAsync(
            DictionaryReads.Of(revise), Team, "pastry-names.csv", "name\nEclair\nParis-Brest\n", TestContext.Current.CancellationToken);

        Assert.Equal(".foundry/dictionaries/pastry-names.csv", revision.Path);
        Assert.Equal("name\r\nEclair\r\n", revision.Current);
        Assert.Equal("name\r\nEclair\r\nParis-Brest\r\n", revision.Revised);
    }

    [Fact]
    public async Task ADictionaryTheTeamSpaceDoesNotHaveIsNotFound()
    {
        var reads = DictionaryReads.Of(revise);
        var token = TestContext.Current.CancellationToken;

        Assert.Equal(" ", (await Assert.ThrowsAsync<DictionaryNotFoundException>(
            () => TeamFolderRevisions.DictionaryAsync(reads, Team, " ", "name\nEclair\n", token).AsTask())).Name);
        await Assert.ThrowsAsync<DictionaryNotFoundException>(
            () => TeamFolderRevisions.DictionaryAsync(reads, Team, "other.csv", "name\nEclair\n", token).AsTask());
    }

    [Fact]
    public async Task AValueIsAddedAsTheLastLineOfItsDictionary()
    {
        folder.Dictionary(Team, "order-status.csv", "status\r\nPENDING\r\nPAID");

        var revision = await TeamFolderRevisions.DictionaryValueAsync(
            DictionaryReads.Of(revise), Team, "order-status.csv", "SHIPPED", TestContext.Current.CancellationToken);

        Assert.Equal("status\r\nPENDING\r\nPAID\r\nSHIPPED\r\n", revision.Revised);
    }

    [Fact]
    public async Task ADictionaryValueIsRefusedForNoDictionaryOrAValueNoDictionaryCouldHold()
    {
        folder.Dictionary(Team, "order-status.csv", "status\nPAID\n");
        var reads = DictionaryReads.Of(revise);
        var token = TestContext.Current.CancellationToken;

        Assert.Equal("null", (await Assert.ThrowsAsync<DictionaryNotFoundException>(
            () => TeamFolderRevisions.DictionaryValueAsync(reads, Team, null, "SHIPPED", token).AsTask())).Name);
        Assert.Equal(" ", (await Assert.ThrowsAsync<DictionaryNotFoundException>(
            () => TeamFolderRevisions.DictionaryValueAsync(reads, Team, " ", "SHIPPED", token).AsTask())).Name);
        await Assert.ThrowsAsync<DictionaryNotFoundException>(
            () => TeamFolderRevisions.DictionaryValueAsync(reads, Team, "other.csv", "SHIPPED", token).AsTask());
        await Assert.ThrowsAsync<DictionaryNotReadableException>(
            () => TeamFolderRevisions.DictionaryValueAsync(reads, Team, "order-status.csv", "A\nB", token).AsTask());
    }

    [Fact]
    public async Task OnlyTheLineOfTheThresholdIsRevised()
    {
        folder.Configure(Team, "prLanguage: fr\nconfidenceThreshold: 0.80\n");

        var revision = await TeamFolderRevisions.ConfidenceThresholdAsync(
            ConfigurationReads.Of(revise), Team, "0.9", TestContext.Current.CancellationToken);

        Assert.Equal(".foundry/config.yaml", revision.Path);
        Assert.Equal("prLanguage: fr\nconfidenceThreshold: 0.80\n", revision.Current);
        Assert.NotEqual(revision.Current, revision.Revised);
        Assert.StartsWith("prLanguage: fr\n", revision.Revised, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ATeamSpaceWithoutConfigurationOfItsOwnRevisesNone()
    {
        var reads = ConfigurationReads.Of(revise);
        var token = TestContext.Current.CancellationToken;

        await Assert.ThrowsAsync<ConfigurationNotFoundException>(
            () => TeamFolderRevisions.ConfidenceThresholdAsync(reads, Team, "0.9", token).AsTask());
        await Assert.ThrowsAsync<ConfigurationNotFoundException>(
            () => TeamFolderRevisions.SpaceSettingsAsync(reads, Team, "en", null, token).AsTask());
    }

    [Fact]
    public async Task ALanguageAloneIsRevisedTheRetentionKeptAsWritten()
    {
        InMemorySpaceFolder space = new();
        space.Configure(Team, "prLanguage: fr\ntraffic:\n  retentionDays: 14\n");
        ITeamFolderRevisionSources reads = new TeamFolderRevisionSources(new TeamSpaceFolderTexts(space), new TeamSpaceMemory(new InMemoryTeamFolderTexts(), IMemoryJournalGateway.None()));

        var revision = await TeamFolderRevisions.SpaceSettingsAsync(
            ConfigurationReads.Of(reads), Team, "en", null, TestContext.Current.CancellationToken);

        Assert.Equal("prLanguage: en\ntraffic:\n  retentionDays: 14\n", revision.Revised);
    }

    [Fact]
    public async Task AValueTheMemoryDoesNotProposeIsNotPromoted()
    {
        await Assert.ThrowsAsync<LearnedValueNotFoundException>(() => TeamFolderRevisions.MemoryAsync(
            MemoryReads.Of(revise), Team, "customer.id", "CUS-20931", TestContext.Current.CancellationToken).AsTask());
    }

    [Fact]
    public async Task AValueTheMemoryProposesIsPromotedToANewFileAGenerationCanRead()
    {
        var token = TestContext.Current.CancellationToken;
        var learned = LearnedValue.Named("customer.id", "CUS-20931")!;
        foreach (var author in new[] { "p1", "p2", "p3" })
        {
            await journal.RecordAsync(Team, MemoryEntry.Confirmed(learned, author), author, token);
        }

        var revision = await TeamFolderRevisions.MemoryAsync(MemoryReads.Of(revise), Team, "customer.id", "CUS-20931", token);

        Assert.Equal(".foundry/memory/" + new MemoryFiles([]).NewFileFor(learned.Field).Value, revision.Path);
        Assert.Equal(string.Empty, revision.Current);
        Assert.Contains("CUS-20931", revision.Revised, StringComparison.Ordinal);
    }
}
