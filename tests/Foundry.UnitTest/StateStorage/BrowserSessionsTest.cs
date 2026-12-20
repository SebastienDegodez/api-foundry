using Foundry.Infrastructure.Security;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.ProposalAdapters;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Time.Testing;

namespace Foundry.UnitTest.StateStorage;

/// <summary>
/// The sessions of the browser kept by Foundry, in the storage every replica shares (the folder of the decisions or the
/// database of the instance's state): what one replica keeps, another reads, until the session expires or is removed; a
/// session kept again replaces the former.
/// </summary>
public sealed class BrowserSessionsTest : IDisposable
{
    private static readonly byte[] Ticket = [1, 2, 3];
    private static readonly byte[] Renewed = [4, 5];

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-browser-sessions-").FullName;
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 20, 9, 0, 0, TimeSpan.Zero));
    private string? database;

    public static TheoryData<string> Modes => ["file", "sqlite"];

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task What_one_replica_keeps_another_reads_and_a_session_kept_again_replaces_the_former(string mode)
    {
        var token = TestContext.Current.CancellationToken;
        var first = SessionsOf(mode);
        var second = SessionsOf(mode);

        await first.SetAsync("s1", Ticket, Until(clock.GetUtcNow().AddHours(8)), token);
        var read = await second.GetAsync("s1", token);
        await second.SetAsync("s1", Renewed, Until(clock.GetUtcNow().AddHours(8)), token);

        Assert.Equal(Ticket, read);
        Assert.Equal(Renewed, first.Get("s1"));
        Assert.Null(await first.GetAsync("another", token));
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task A_removed_or_expired_session_reads_as_none(string mode)
    {
        var token = TestContext.Current.CancellationToken;
        var sessions = SessionsOf(mode);
        await sessions.SetAsync("removed", Ticket, Until(clock.GetUtcNow().AddHours(8)), token);
        await sessions.SetAsync("expired", Ticket, Until(clock.GetUtcNow().AddMinutes(5)), token);

        await sessions.RemoveAsync("removed", token);
        clock.Advance(TimeSpan.FromMinutes(6));

        Assert.Equal(((byte[]?)null, (byte[]?)null), (await sessions.GetAsync("removed", token), await sessions.GetAsync("expired", token)));
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task A_session_kept_without_an_absolute_end_is_refused(string mode) =>
        await Assert.ThrowsAsync<ArgumentException>(() =>
            SessionsOf(mode).SetAsync("s1", Ticket, new DistributedCacheEntryOptions { SlidingExpiration = TimeSpan.FromHours(8) }, TestContext.Current.CancellationToken));

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }

    private static DistributedCacheEntryOptions Until(DateTimeOffset end) => new() { AbsoluteExpiration = end };

    /// <summary>A replica's store: every replica of a test reads and writes the same folder or the same database.</summary>
    private IDistributedCache SessionsOf(string mode) => mode == "file"
        ? new FileBrowserSessions(folder, clock)
        : new DatabaseBrowserSessions(new SqliteStateDatabase(database ??= SqliteSchema.AppliedIn(folder)), clock);
}
