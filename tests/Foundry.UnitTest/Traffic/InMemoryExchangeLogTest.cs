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
    public void Keeps_each_team_space_apart_forgets_the_oldest_beyond_its_limit_and_before_a_retention()
    {
        var log = new InMemoryExchangeLog(2, 1_000, 10_000);
        log.Append(Payments, Received(Now.AddSeconds(-30), 1, []));
        log.Append(Payments, Received(Now.AddSeconds(-20), 2, []));
        log.Append(Payments, Received(Now.AddSeconds(-10), 3, []));

        Assert.Equal(5, log.History(Payments).IgnoredCount());
        log.ForgetBefore(Payments, Now.AddSeconds(-15));
        Assert.Equal(3, log.History(Payments).IgnoredCount());
        Assert.Null(log.History(Claims).LastReceivedAt());
        log.ForgetBefore(Claims, Now);
        Assert.Equal([Payments], log.TeamSpaces());
        log.ForgetBefore(Payments, Now);
        Assert.Empty(log.TeamSpaces());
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
    public void Tiny_exchanges_cost_what_holds_them_so_a_team_space_cannot_keep_countless_ones()
    {
        var log = new InMemoryExchangeLog(1_000, 5_000, 1_000_000);
        for (var second = 0; second < 20; second++)
        {
            log.Append(Payments, Received(Now.AddSeconds(second), 1, [Exchange(string.Empty)]));
        }

        Assert.Equal(9, log.History(Payments).IgnoredCount());
    }

    [Fact]
    public void Forgets_the_oldest_past_its_characters_but_keeps_the_last_reception_alone()
    {
        var log = new InMemoryExchangeLog(10, 1_200, 10_000);
        log.Append(Payments, Received(Now.AddSeconds(-30), 1, [Exchange("{}")]));
        log.Append(Payments, Received(Now.AddSeconds(-20), 2, [Exchange("{}")]));
        Assert.Equal(3, log.History(Payments).IgnoredCount());

        log.Append(Payments, Received(Now.AddSeconds(-10), 4, [Exchange("{}")]));
        Assert.Equal(6, log.History(Payments).IgnoredCount());

        log.Append(Payments, Received(Now, 8, [Exchange(new string('x', 1_000))]));
        Assert.Equal(8, log.History(Payments).IgnoredCount());
        log.ForgetBefore(Payments, Now.AddSeconds(-1));
        log.Append(Payments, Received(Now, 16, [Exchange("{}")]));
        Assert.Equal(16, log.History(Payments).IgnoredCount());
    }

    [Fact]
    public void Forgets_the_oldest_reception_of_the_replica_past_the_characters_of_all_team_spaces()
    {
        var log = new InMemoryExchangeLog(10, 10_000, 1_700);
        log.Append(Payments, Received(Now.AddSeconds(-30), 1, [Exchange("{}")]));
        log.Append(Claims, Received(Now.AddSeconds(-20), 2, [Exchange("{}")]));
        log.Append(Payments, Received(Now.AddSeconds(-10), 4, [Exchange("{}")]));
        Assert.Equal(5, log.History(Payments).IgnoredCount());
        Assert.Equal(2, log.History(Claims).IgnoredCount());

        log.Append(Payments, Received(Now, 8, [Exchange("{}")]));
        Assert.Equal([Payments, Claims], log.TeamSpaces().ToHashSet());
        Assert.Equal(12, log.History(Payments).IgnoredCount());
        Assert.Equal(2, log.History(Claims).IgnoredCount());

        log.Append(Claims, Received(Now.AddSeconds(10), 16, [Exchange(new string('x', 2_000))]));
        Assert.Equal([Claims], log.TeamSpaces());
        Assert.Equal(16, log.History(Claims).IgnoredCount());

        log.ForgetBefore(Claims, Now.AddSeconds(20));
        log.Append(Payments, Received(Now.AddSeconds(20), 32, [Exchange("{}")]));
        log.Append(Claims, Received(Now.AddSeconds(30), 64, [Exchange("{}")]));
        log.Append(Payments, Received(Now.AddSeconds(40), 128, [Exchange("{}")]));
        Assert.Equal(160, log.History(Payments).IgnoredCount());
        Assert.Equal(64, log.History(Claims).IgnoredCount());
    }

    [Fact]
    public void Its_traffic_is_complete_since_the_first_reception_though_a_retention_forgets_it()
    {
        var log = new InMemoryExchangeLog(10, 10_000, 100_000);
        Assert.Null(log.CompleteSince(Payments));
        log.Append(Payments, Received(Now.AddSeconds(-30), 0, []));
        log.Append(Payments, Received(Now.AddSeconds(-10), 0, []));
        log.ForgetBefore(Payments, Now.AddSeconds(-20));

        Assert.Equal(Now.AddSeconds(-30), log.CompleteSince(Payments));
        Assert.Null(log.CompleteSince(Claims));
    }

    [Fact]
    public void Once_a_bound_made_it_forget_a_reception_its_traffic_is_complete_only_since_the_oldest_kept()
    {
        var log = new InMemoryExchangeLog(2, 10_000, 100_000);
        log.Append(Payments, Received(Now.AddSeconds(-30), 0, []));
        log.Append(Payments, Received(Now.AddSeconds(-20), 0, []));
        Assert.Equal(Now.AddSeconds(-30), log.CompleteSince(Payments));
        log.Append(Payments, Received(Now.AddSeconds(-10), 0, []));

        Assert.Equal(Now.AddSeconds(-20), log.CompleteSince(Payments));
    }

    [Fact]
    public void When_another_team_space_makes_the_replica_forget_a_reception_its_traffic_is_complete_only_since_the_oldest_kept()
    {
        var log = new InMemoryExchangeLog(10, 10_000, 1_700);
        log.Append(Payments, Received(Now.AddSeconds(-30), 0, [Exchange("{}")]));
        log.Append(Payments, Received(Now.AddSeconds(-20), 0, [Exchange("{}")]));
        log.Append(Claims, Received(Now.AddSeconds(-10), 0, [Exchange("{}")]));
        Assert.Equal(Now.AddSeconds(-30), log.CompleteSince(Payments));

        log.Append(Claims, Received(Now, 0, [Exchange("{}")]));

        Assert.Equal(Now.AddSeconds(-20), log.CompleteSince(Payments));
        Assert.Equal(Now.AddSeconds(-10), log.CompleteSince(Claims));
        log.Append(Claims, Received(Now.AddSeconds(10), 0, [Exchange("{}")]));
        Assert.Equal([Claims], log.TeamSpaces());
        Assert.Null(log.CompleteSince(Payments));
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
