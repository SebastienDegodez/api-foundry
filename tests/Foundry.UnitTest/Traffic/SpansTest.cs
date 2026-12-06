using System.Globalization;
using Foundry.Domain.Traffic;
using HttpMethod = Foundry.Domain.Traffic.HttpMethod;

namespace Foundry.UnitTest.Traffic;

/// <summary>
/// What makes a span an exchange, how its attributes are read (E2.2, E2.7), the retention (§11 Données) and the team
/// token (E2.7): technical cases the acceptance criteria do not decide one by one, swept here. Java: SpansTest.
/// </summary>
public sealed class SpansTest
{
    private static readonly Dictionary<string, string> Read = new()
    {
        ["http.request.method"] = "GET",
        ["url.path"] = "/pastry/Millefeuille",
        ["http.response.status_code"] = "200",
    };

    [Theory]
    [InlineData(SpanKind.Unspecified)]
    [InlineData(SpanKind.Internal)]
    [InlineData(SpanKind.Client)]
    [InlineData(SpanKind.Producer)]
    [InlineData(SpanKind.Consumer)]
    public void Only_a_server_span_becomes_an_exchange(SpanKind kind) =>
        Assert.Null(new Span(kind, new SpanAttributes(Read)).Exchange(BodyAttributes.Standard()));

    [Theory]
    [InlineData("http.request.method")]
    [InlineData("url.path")]
    [InlineData("http.response.status_code")]
    public void A_server_span_without_method_path_or_status_is_ignored(string missing)
    {
        var attributes = new Dictionary<string, string>(Read);
        attributes.Remove(missing);

        var reception = new Spans([new Span(SpanKind.Server, new SpanAttributes(attributes))]).Receive(BodyAttributes.Standard());

        Assert.Equal((0, 1), (reception.Exchanges.Count, reception.Ignored.Count));
    }

    [Theory]
    [InlineData("200", true)]
    [InlineData("100", true)]
    [InlineData("599", true)]
    [InlineData("099", false)]
    [InlineData("600", false)]
    [InlineData("20", false)]
    [InlineData("OK", false)]
    [InlineData(" ", false)]
    public void The_status_is_a_three_digit_code(string status, bool kept)
    {
        var attributes = new Dictionary<string, string>(Read) { ["http.response.status_code"] = status };

        Assert.Equal(kept, new Span(SpanKind.Server, new SpanAttributes(attributes)).Exchange(BodyAttributes.Standard()) is not null);
    }

    [Fact]
    public void Header_names_are_lower_cased_the_first_in_name_order_kept()
    {
        var attributes = new Dictionary<string, string>(Read)
        {
            ["http.request.header.Accept"] = "text/plain",
            ["http.request.header.accept"] = "application/json",
            ["http.request.header.X-Request-Id"] = "42",
        };

        var exchange = new Span(SpanKind.Server, new SpanAttributes(attributes)).Exchange(BodyAttributes.Standard());

        Assert.Equal(new Dictionary<string, string> { ["accept"] = "text/plain", ["x-request-id"] = "42" }, exchange!.Request.Message.Headers.Values);
    }

    [Fact]
    public void The_exchange_keeps_query_headers_and_the_first_body_attribute_that_carries_one()
    {
        var attributes = new Dictionary<string, string>(Read)
        {
            ["url.query"] = "size=S",
            ["http.request.header.accept"] = "application/json",
            ["http.response.header.content-type"] = "application/json",
            ["http.request.body.content"] = " ",
            ["request_body"] = "{\"size\":\"S\"}",
            ["response_body"] = "{\"alias\":true}",
            ["http.response.body.content"] = "{\"standard\":true}",
            ["db.system.name"] = "postgresql",
        };

        var exchange = new Span(SpanKind.Server, new SpanAttributes(attributes))
            .Exchange(BodyAttributes.WithAliases([" request_body ", ""], ["response_body"]));

        Assert.NotNull(exchange);
        Assert.Equal(new RequestLine(new HttpMethod("GET"), new RequestTarget("/pastry/Millefeuille", "size=S")), exchange.Request.Line);
        Assert.Equal(new Dictionary<string, string> { ["accept"] = "application/json" }, exchange.Request.Message.Headers.Values);
        Assert.Equal(new MessageBody("{\"size\":\"S\"}"), exchange.Request.Message.Body);
        Assert.Equal(new Dictionary<string, string> { ["content-type"] = "application/json" }, exchange.Response.Message.Headers.Values);
        Assert.Equal(new MessageBody("{\"standard\":true}"), exchange.Response.Message.Body);
        Assert.Equal(new StatusCode(200), exchange.Response.Status);
        Assert.Equal(["http.request.body.content", "request_body"],
            BodyAttributes.WithAliases([" request_body ", "", "http.request.body.content"], []).Request.Names);
    }

    [Fact]
    public void Span_attributes_are_equal_only_when_each_of_their_values_is()
    {
        var read = new SpanAttributes(Read);

        Assert.Equal(read, new SpanAttributes(new Dictionary<string, string>(Read)));
        Assert.NotEqual(read, new SpanAttributes(new Dictionary<string, string>(Read) { ["url.path"] = "/pastry/Eclair" }));
    }

    [Fact]
    public void The_report_counts_exchanges_ignored_spans_and_incomplete_exchanges()
    {
        var complete = new Span(SpanKind.Server, new SpanAttributes(new Dictionary<string, string>(Read) { ["http.response.body.content"] = "{}" }));
        var incomplete = new Span(SpanKind.Server, new SpanAttributes(Read));
        var query = new Span(SpanKind.Client, new SpanAttributes(new Dictionary<string, string> { ["db.system.name"] = "postgresql" }));

        var reception = new Spans([complete, incomplete, query, query]).Receive(BodyAttributes.Standard());

        Assert.Equal((2, 2, 1L), (reception.Exchanges.Count, reception.Ignored.Count, reception.Exchanges.IncompleteCount));
    }

    [Fact]
    public void The_history_keeps_what_its_retention_keeps_and_counts_it()
    {
        var now = DateTimeOffset.Parse("2026-12-03T14:02:00Z", CultureInfo.InvariantCulture);
        var week = RetentionPeriod.DefaultPeriod();
        var one = new Spans([new Span(SpanKind.Server, new SpanAttributes(Read)), new Span(SpanKind.Client, new SpanAttributes([]))])
            .Receive(BodyAttributes.Standard());
        var history = new TrafficHistory(
        [
            new ReceivedTraffic(week.OldestKept(now).AddSeconds(-1), one), new ReceivedTraffic(week.OldestKept(now), one), new ReceivedTraffic(now, one),
        ]);

        var kept = history.KeptSince(week.OldestKept(now));

        Assert.Equal((2, 2, 2L), (kept.Exchanges().Count, kept.IgnoredCount(), kept.Exchanges().IncompleteCount));
        Assert.Equal(now, kept.LastReceivedAt());
        Assert.Null(TrafficHistory.Empty().LastReceivedAt());
        Assert.Equal(7, week.Days);
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    public void A_retention_is_at_least_one_day(long days)
    {
        Assert.Throws<RetentionPeriodInvalidException>(() => RetentionPeriod.OfDays(days));
        Assert.Equal(1, RetentionPeriod.OfDays(1).Days);
    }

    [Fact]
    public void A_token_is_shown_masked_only()
    {
        var token = new TrafficToken("fdy_5b0e9c71d4a2e83f2a");

        Assert.Equal("fdy_••••••••3f2a", token.Masked());
        Assert.Equal("fdy_••••••••3f2a", token.ToString());
        Assert.Equal("••••••••3f2a", new TrafficToken("5b0e9c71d4a2e83f2a").Masked());
        Assert.Equal("••••••••cret", new TrafficToken("almost_the_whole_secret").Masked());
    }

    [Theory]
    [InlineData("fdy_5b0e9c71d4a")]
    [InlineData("fdy_5b0e9c71 d4a2e83f2a")]
    [InlineData("fdy_5b0e9c71\td4a2e83f2a")]
    public void A_token_holds_at_least_sixteen_characters_and_no_space(string value)
    {
        Assert.Throws<TrafficTokenInvalidException>(() => new TrafficToken(value));
        Assert.Equal(16, new TrafficToken("fdy_5b0e9c71d4a2").Value.Length);
    }

    [Fact]
    public void A_missing_token_is_invalid() => Assert.Throws<TrafficTokenInvalidException>(() => new TrafficToken(null));

    [Fact]
    public void Attribute_names_headers_and_span_attributes_are_equal_by_value()
    {
        var names = new AttributeNames(["http.response.body.content", "response_body"]);
        var headers = new Headers(new Dictionary<string, string> { ["accept"] = "application/json" });
        var attributes = new SpanAttributes(new Dictionary<string, string> { ["url.path"] = "/pastry/Baba" });

        Assert.Equal([true, true, true], new[]
        {
            names.Equals(new AttributeNames(["http.response.body.content", "response_body"])),
            headers.Equals(new Headers(new Dictionary<string, string> { ["accept"] = "application/json" })),
            attributes.Equals(new SpanAttributes(new Dictionary<string, string> { ["url.path"] = "/pastry/Baba" })),
        });
        Assert.Equal([false, false, false], new[]
        {
            names.Equals(new AttributeNames(["response_body"])),
            headers.Equals(new Headers(new Dictionary<string, string> { ["accept"] = "text/plain" })),
            attributes.Equals(new SpanAttributes(new Dictionary<string, string> { ["url.path"] = "/pastry/Eclair" })),
        });
        Assert.Equal([false, false, false], new[] { names.Equals(names.Names), headers.Equals(headers.Values), attributes.Equals("/pastry/Baba") });
        Assert.Equal(
            [new AttributeNames(["http.response.body.content", "response_body"]).GetHashCode(),
                new Headers(new Dictionary<string, string> { ["accept"] = "application/json" }).GetHashCode(),
                new SpanAttributes(new Dictionary<string, string> { ["url.path"] = "/pastry/Baba" }).GetHashCode()],
            new[] { names.GetHashCode(), headers.GetHashCode(), attributes.GetHashCode() });
    }
}
