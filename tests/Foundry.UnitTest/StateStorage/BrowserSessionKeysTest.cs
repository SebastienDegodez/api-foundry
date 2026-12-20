using Foundry.Infrastructure.Security;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.ProposalAdapters;

namespace Foundry.UnitTest.StateStorage;

/// <summary>
/// The keys that protect the browser session, in the storage every replica shares (the folder of the decisions or the
/// database of the instance's state): what one replica keeps, another reads; a key is kept once, never rewritten.
/// </summary>
public sealed class BrowserSessionKeysTest : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("foundry-browser-session-keys-").FullName;

    public static TheoryData<string> Modes => ["file", "sqlite"];

    [Theory]
    [MemberData(nameof(Modes))]
    public void What_one_replica_keeps_another_reads_and_a_key_is_kept_once(string mode)
    {
        var first = KeysOf(mode);
        var second = KeysOf(mode);

        first.Keep("key-1", "<key id=\"1\" />");
        second.Keep("key-2", "<key id=\"2\" />");
        first.Keep("key-1", "<key id=\"another\" />");

        Assert.Equal(["<key id=\"1\" />", "<key id=\"2\" />"], second.All().Order(StringComparer.Ordinal));
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public void No_key_kept_yet_reads_none(string mode) => Assert.Empty(KeysOf(mode).All());

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }

    private string? database;

    /// <summary>A replica's store: every replica of a test reads and writes the same folder or the same database.</summary>
    private IBrowserSessionKeyStore KeysOf(string mode) => mode == "file"
        ? new FileBrowserSessionKeys(folder)
        : new DatabaseBrowserSessionKeys(new SqliteStateDatabase(database ??= SqliteSchema.AppliedIn(folder)));
}
