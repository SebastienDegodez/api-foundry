using Foundry.Infrastructure.Security;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.ProposalAdapters;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.UnitTest.StateStorage;

/// <summary>
/// The keys that protect the browser session. In PostgreSQL mode they are kept in the database every replica shares (here
/// its SQL, run on SQLite): what one replica keeps, another reads, and a key is kept once. In the other modes the key
/// comes from the configuration (<c>foundry.bff.cookie-key-file</c>, a file mounted from a Secret): every replica given
/// the same file opens what another protected, nothing is written, and a missing or too short key stops the start.
/// </summary>
public sealed class BrowserSessionKeysTest : IDisposable
{
    private const string KeySetting = "FOUNDRY_BFF_COOKIE_KEY_FILE";

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-browser-session-keys-").FullName;

    [Fact]
    public void A_key_one_replica_keeps_in_the_database_another_reads_and_it_is_kept_once()
    {
        var database = SqliteSchema.AppliedIn(folder);
        var first = new DatabaseBrowserSessionKeys(new SqliteStateDatabase(database));
        var second = new DatabaseBrowserSessionKeys(new SqliteStateDatabase(database));

        first.Keep("key-1", "<key id=\"1\" />");
        second.Keep("key-2", "<key id=\"2\" />");
        first.Keep("key-1", "<key id=\"another\" />");

        Assert.Equal(["<key id=\"1\" />", "<key id=\"2\" />"], second.All().Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    public void Replicas_given_the_same_configured_key_open_what_another_protected_and_write_no_key(string mode)
    {
        var keyFile = KeyFile(Convert.ToBase64String(Enumerable.Range(0, 64).Select(index => (byte)index).ToArray()));
        var first = Protection(mode, keyFile);
        var second = Protection(mode, keyFile);

        var protectedText = first.CreateProtector("test").Protect("the session");

        Assert.Equal("the session", second.CreateProtector("test").Unprotect(protectedText));
        Assert.False(Directory.Exists(Path.Combine(folder, "decisions", ".browser-session", "keys")));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("c2hvcnQ=")]
    public void Outside_postgresql_a_missing_or_too_short_key_stops_the_start_naming_the_setting(string? key)
    {
        var settings = new Dictionary<string, string?> { ["foundry:decisions:directory"] = Path.Combine(folder, "decisions") };
        if (key is not null)
        {
            settings[KeySetting] = KeyFile(key);
        }

        var refused = Assert.Throws<ArgumentException>(() =>
            new ServiceCollection().AddBrowserSessionModule(new ConfigurationBuilder().AddInMemoryCollection(settings).Build()));

        Assert.StartsWith(KeySetting, refused.Message, StringComparison.Ordinal);
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }

    private string KeyFile(string content)
    {
        var file = Path.Combine(folder, Guid.NewGuid().ToString("N") + ".key");
        File.WriteAllText(file, content);
        return file;
    }

    private IDataProtectionProvider Protection(string mode, string keyFile)
    {
        var settings = new Dictionary<string, string?>
        {
            ["foundry:decisions:directory"] = Path.Combine(folder, "decisions"),
            [KeySetting] = keyFile,
        };
        if (mode == "sqlite")
        {
            settings["foundry:storage:mode"] = "sqlite";
            settings["foundry:storage:sqlite:path"] = SqliteSchema.AppliedIn(folder);
        }

        var services = new ServiceCollection();
        services.AddBrowserSessionModule(new ConfigurationBuilder().AddInMemoryCollection(settings).Build());
        return services.BuildServiceProvider().GetRequiredService<IDataProtectionProvider>();
    }
}
