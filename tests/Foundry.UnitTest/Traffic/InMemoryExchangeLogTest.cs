using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;
using Foundry.Infrastructure.Traffic;
using HttpMethod = Foundry.Domain.Traffic.HttpMethod;

namespace Foundry.UnitTest.Traffic;

/// <summary>The exchange log kept per team space in the replica's memory (§11).</summary>
public sealed class InMemoryExchangeLogTest
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly TeamSpaceId Claims = new("claims-team");
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-12-03T14:02:00Z", System.Globalization.CultureInfo.InvariantCulture);

    [Fact]
    public async Task Keeps_each_team_space_apart_forgets_the_oldest_beyond_its_limit_and_before_a_retention()
    {
        var log = new InMemoryExchangeLog(2, 1_000, 10_000);
        await log.AppendAsync(Payments, Received(Now.AddSeconds(-30), 1, []), TestContext.Current.CancellationToken);
        await log.AppendAsync(Payments, Received(Now.AddSeconds(-20), 2, []), TestContext.Current.CancellationToken);
        await log.AppendAsync(Payments, Received(Now.AddSeconds(-10), 3, []), TestContext.Current.CancellationToken);

        Assert.Equal(5, (await log.HistoryAsync(Payments, TestContext.Current.CancellationToken)).IgnoredCount());
        await log.ForgetBeforeAsync(Payments, Now.AddSeconds(-15), TestContext.Current.CancellationToken);
        Assert.Equal(3, (await log.HistoryAsync(Payments, TestContext.Current.CancellationToken)).IgnoredCount());
        Assert.Null((await log.HistoryAsync(Claims, TestContext.Current.CancellationToken)).LastReceivedAt());
        await log.ForgetBeforeAsync(Claims, Now, TestContext.Current.CancellationToken);
        Assert.Equal([Payments], await log.TeamSpacesAsync(TestContext.Current.CancellationToken));
        await log.ForgetBeforeAsync(Payments, Now, TestContext.Current.CancellationToken);
        Assert.Empty(await log.TeamSpacesAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public void Counts_the_characters_of_each_exchange_and_what_holds_it()
    {
        // GET + /pastry/Baba + size=S + accept application/json + {} → 3 + 12 + 6 + 22 + 2, plus 512 for the objects
        // holding the exchange
        Assert.Equal(557, InMemoryExchangeLog.Characters(Received(Now, 0, [Exchange("{}")])));
        Assert.Equal(1114, InMemoryExchangeLog.Characters(Received(Now, 0, [Exchange("{}"), Exchange("{}")])));
        Assert.Equal(0, InMemoryExchangeLog.Characters(Received(Now, 0, [])));
    }

    [Fact]
    public void Counts_the_service_and_the_host_of_its_flow()
    {
        var plain = Exchange("{}");
        // + orders-svc + orders.local → 10 + 12
        var named = new Exchange(Flow.Observed("orders-svc", "orders.local"), plain.Call);
        Assert.Equal(579, InMemoryExchangeLog.Characters(Received(Now, 0, [named])));
    }

    [Fact]
    public async Task Tiny_exchanges_cost_what_holds_them_so_a_team_space_cannot_keep_countless_ones()
    {
        var log = new InMemoryExchangeLog(1_000, 5_000, 1_000_000);
        for (var second = 0; second < 20; second++)
        {
            await log.AppendAsync(Payments, Received(Now.AddSeconds(second), 1, [Exchange(string.Empty)]), TestContext.Current.CancellationToken);
        }

        Assert.Equal(9, (await log.HistoryAsync(Payments, TestContext.Current.CancellationToken)).IgnoredCount());
    }

    [Fact]
    public async Task Forgets_the_oldest_past_its_characters_but_keeps_the_last_reception_alone()
    {
        var log = new InMemoryExchangeLog(10, 1_200, 10_000);
        await log.AppendAsync(Payments, Received(Now.AddSeconds(-30), 1, [Exchange("{}")]), TestContext.Current.CancellationToken);
        await log.AppendAsync(Payments, Received(Now.AddSeconds(-20), 2, [Exchange("{}")]), TestContext.Current.CancellationToken);
        Assert.Equal(3, (await log.HistoryAsync(Payments, TestContext.Current.CancellationToken)).IgnoredCount());

        await log.AppendAsync(Payments, Received(Now.AddSeconds(-10), 4, [Exchange("{}")]), TestContext.Current.CancellationToken);
        Assert.Equal(6, (await log.HistoryAsync(Payments, TestContext.Current.CancellationToken)).IgnoredCount());

        await log.AppendAsync(Payments, Received(Now, 8, [Exchange(new string('x', 1_000))]), TestContext.Current.CancellationToken);
        Assert.Equal(8, (await log.HistoryAsync(Payments, TestContext.Current.CancellationToken)).IgnoredCount());
        await log.ForgetBeforeAsync(Payments, Now.AddSeconds(-1), TestContext.Current.CancellationToken);
        await log.AppendAsync(Payments, Received(Now, 16, [Exchange("{}")]), TestContext.Current.CancellationToken);
        Assert.Equal(16, (await log.HistoryAsync(Payments, TestContext.Current.CancellationToken)).IgnoredCount());
    }

    [Fact]
    public async Task Forgets_the_oldest_reception_of_the_replica_past_the_characters_of_all_team_spaces()
    {
        var log = new InMemoryExchangeLog(10, 10_000, 1_700);
        await log.AppendAsync(Payments, Received(Now.AddSeconds(-30), 1, [Exchange("{}")]), TestContext.Current.CancellationToken);
        await log.AppendAsync(Claims, Received(Now.AddSeconds(-20), 2, [Exchange("{}")]), TestContext.Current.CancellationToken);
        await log.AppendAsync(Payments, Received(Now.AddSeconds(-10), 4, [Exchange("{}")]), TestContext.Current.CancellationToken);
        Assert.Equal(5, (await log.HistoryAsync(Payments, TestContext.Current.CancellationToken)).IgnoredCount());
        Assert.Equal(2, (await log.HistoryAsync(Claims, TestContext.Current.CancellationToken)).IgnoredCount());

        await log.AppendAsync(Payments, Received(Now, 8, [Exchange("{}")]), TestContext.Current.CancellationToken);
        Assert.Equal([Payments, Claims], (await log.TeamSpacesAsync(TestContext.Current.CancellationToken)).ToHashSet());
        Assert.Equal(12, (await log.HistoryAsync(Payments, TestContext.Current.CancellationToken)).IgnoredCount());
        Assert.Equal(2, (await log.HistoryAsync(Claims, TestContext.Current.CancellationToken)).IgnoredCount());

        await log.AppendAsync(Claims, Received(Now.AddSeconds(10), 16, [Exchange(new string('x', 2_000))]), TestContext.Current.CancellationToken);
        Assert.Equal([Claims], await log.TeamSpacesAsync(TestContext.Current.CancellationToken));
        Assert.Equal(16, (await log.HistoryAsync(Claims, TestContext.Current.CancellationToken)).IgnoredCount());

        await log.ForgetBeforeAsync(Claims, Now.AddSeconds(20), TestContext.Current.CancellationToken);
        await log.AppendAsync(Payments, Received(Now.AddSeconds(20), 32, [Exchange("{}")]), TestContext.Current.CancellationToken);
        await log.AppendAsync(Claims, Received(Now.AddSeconds(30), 64, [Exchange("{}")]), TestContext.Current.CancellationToken);
        await log.AppendAsync(Payments, Received(Now.AddSeconds(40), 128, [Exchange("{}")]), TestContext.Current.CancellationToken);
        Assert.Equal(160, (await log.HistoryAsync(Payments, TestContext.Current.CancellationToken)).IgnoredCount());
        Assert.Equal(64, (await log.HistoryAsync(Claims, TestContext.Current.CancellationToken)).IgnoredCount());
    }

    [Fact]
    public async Task Its_traffic_is_complete_since_the_first_reception_though_a_retention_forgets_it()
    {
        var log = new InMemoryExchangeLog(10, 10_000, 100_000);
        Assert.Null(await log.CompleteSinceAsync(Payments, TestContext.Current.CancellationToken));
        await log.AppendAsync(Payments, Received(Now.AddSeconds(-30), 0, []), TestContext.Current.CancellationToken);
        await log.AppendAsync(Payments, Received(Now.AddSeconds(-10), 0, []), TestContext.Current.CancellationToken);
        await log.ForgetBeforeAsync(Payments, Now.AddSeconds(-20), TestContext.Current.CancellationToken);

        Assert.Equal(Now.AddSeconds(-30), await log.CompleteSinceAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Null(await log.CompleteSinceAsync(Claims, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Once_a_bound_made_it_forget_a_reception_its_traffic_is_complete_only_since_the_oldest_kept()
    {
        var log = new InMemoryExchangeLog(2, 10_000, 100_000);
        await log.AppendAsync(Payments, Received(Now.AddSeconds(-30), 0, []), TestContext.Current.CancellationToken);
        await log.AppendAsync(Payments, Received(Now.AddSeconds(-20), 0, []), TestContext.Current.CancellationToken);
        Assert.Equal(Now.AddSeconds(-30), await log.CompleteSinceAsync(Payments, TestContext.Current.CancellationToken));
        await log.AppendAsync(Payments, Received(Now.AddSeconds(-10), 0, []), TestContext.Current.CancellationToken);

        Assert.Equal(Now.AddSeconds(-20), await log.CompleteSinceAsync(Payments, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task When_another_team_space_makes_the_replica_forget_a_reception_its_traffic_is_complete_only_since_the_oldest_kept()
    {
        var log = new InMemoryExchangeLog(10, 10_000, 1_700);
        await log.AppendAsync(Payments, Received(Now.AddSeconds(-30), 0, [Exchange("{}")]), TestContext.Current.CancellationToken);
        await log.AppendAsync(Payments, Received(Now.AddSeconds(-20), 0, [Exchange("{}")]), TestContext.Current.CancellationToken);
        await log.AppendAsync(Claims, Received(Now.AddSeconds(-10), 0, [Exchange("{}")]), TestContext.Current.CancellationToken);
        Assert.Equal(Now.AddSeconds(-30), await log.CompleteSinceAsync(Payments, TestContext.Current.CancellationToken));

        await log.AppendAsync(Claims, Received(Now, 0, [Exchange("{}")]), TestContext.Current.CancellationToken);

        Assert.Equal(Now.AddSeconds(-20), await log.CompleteSinceAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Equal(Now.AddSeconds(-10), await log.CompleteSinceAsync(Claims, TestContext.Current.CancellationToken));
        await log.AppendAsync(Claims, Received(Now.AddSeconds(10), 0, [Exchange("{}")]), TestContext.Current.CancellationToken);
        Assert.Equal([Claims], await log.TeamSpacesAsync(TestContext.Current.CancellationToken));
        Assert.Null(await log.CompleteSinceAsync(Payments, TestContext.Current.CancellationToken));
    }

    private static Exchange Exchange(string body) =>
        Foundry.Domain.Traffic.Exchange.Imported(
            new ExchangeRequest(
                new RequestLine(new HttpMethod("GET"), new RequestTarget("/pastry/Baba", "size=S")),
                new HttpMessage(new Headers(new Dictionary<string, string> { ["accept"] = "application/json" }), null)),
            new ExchangeResponse(new StatusCode(200), new HttpMessage(new Headers([]), new MessageBody(body))));

    private static ReceivedTraffic Received(DateTimeOffset at, int ignored, IEnumerable<Exchange> exchanges) =>
        new(at, new Reception(new Exchanges(exchanges), new IgnoredSpans(ignored)));
}
