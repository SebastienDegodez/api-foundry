using Foundry.Infrastructure.Security;
using Foundry.Infrastructure.Stores;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Time.Testing;

namespace Foundry.IntegrationTest.StateStorage;

/// <summary>
/// The keys and the sessions of the browser in PostgreSQL, the database every replica shares in production: what one
/// replica keeps, another reads; a key is kept once; a session kept again replaces the former; a removed or ended session
/// reads as none. Each test has a database of its own, a copy of the one whose schema Atlas applied.
/// </summary>
public sealed class PostgresBrowserSessionStoresTest(PostgresServer postgres) : IClassFixture<PostgresServer>, IAsyncLifetime
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 20, 9, 0, 0, TimeSpan.Zero));
    private string database = "";
    private PostgresStateDatabase? first;
    private PostgresStateDatabase? second;

    public async ValueTask InitializeAsync()
    {
        database = await postgres.AppliedDatabaseAsync();
        first = new PostgresStateDatabase(postgres.SecretOf(database));
        second = new PostgresStateDatabase(postgres.SecretOf(database));
    }

    public async ValueTask DisposeAsync()
    {
        await first!.DisposeAsync();
        await second!.DisposeAsync();
        await postgres.ExecuteAsync("foundry", "SELECT count(pg_terminate_backend(pid)) FROM pg_stat_activity WHERE datname = '" + database + "'");
    }

    [Fact]
    public void A_key_one_replica_keeps_another_reads_and_it_is_kept_once()
    {
        new DatabaseBrowserSessionKeys(first!).Keep("key-1", "<key id=\"1\" />");
        new DatabaseBrowserSessionKeys(second!).Keep("key-1", "<key id=\"another\" />");

        Assert.Equal(["<key id=\"1\" />"], new DatabaseBrowserSessionKeys(second!).All());
    }

    [Fact]
    public async Task A_session_one_replica_keeps_another_reads_until_it_is_removed_or_ends()
    {
        var token = TestContext.Current.CancellationToken;
        var one = new DatabaseBrowserSessions(first!, clock);
        var other = new DatabaseBrowserSessions(second!, clock);
        await one.SetAsync("kept", [1, 2, 3], Until(clock.GetUtcNow().AddHours(8)), token);
        await one.SetAsync("removed", [1], Until(clock.GetUtcNow().AddHours(8)), token);
        await one.SetAsync("ended", [1], Until(clock.GetUtcNow().AddMinutes(5)), token);

        var read = await other.GetAsync("kept", token);
        await other.SetAsync("kept", [4, 5], Until(clock.GetUtcNow().AddHours(8)), token);
        await other.RemoveAsync("removed", token);
        clock.Advance(TimeSpan.FromMinutes(6));

        Assert.Equal([1, 2, 3], read);
        Assert.Equal([4, 5], one.Get("kept"));
        Assert.Equal(((byte[]?)null, (byte[]?)null), (await one.GetAsync("removed", token), await one.GetAsync("ended", token)));
    }

    private static DistributedCacheEntryOptions Until(DateTimeOffset end) => new() { AbsoluteExpiration = end };
}
