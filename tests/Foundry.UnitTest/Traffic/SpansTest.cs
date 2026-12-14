using System.Globalization;
using Foundry.Domain.Traffic;
using HttpMethod = Foundry.Domain.Traffic.HttpMethod;

namespace Foundry.UnitTest.Traffic;

/// <summary>
/// What makes a span an exchange, how its attributes are read (E2.2, E2.7), the retention (§11 Données) and the team
/// token (E2.7): technical cases the acceptance criteria do not decide one by one, swept here.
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
    [InlineData("100", true)]
    [InlineData("099", false)]
    [InlineData("600", false)]
    [InlineData("20", false)]
    [InlineData("OK", false)]
    public void The_status_is_a_three_digit_code(string status, bool kept)
    {
        var attributes = new Dictionary<string, string>(Read) { ["http.response.status_code"] = status };

        Assert.Equal(kept, new Span(SpanKind.Server, new SpanAttributes(attributes)).Exchange(BodyAttributes.Standard()) is not null);
    }

    [Fact]
    public void The_caller_is_the_service_of_the_parent_client_span_of_the_same_trace_failing_one_the_foundry_caller_header()
    {
        const string Trace = "4bf92f3577b34da6a3ce929d0e0e4736";
        var spans = new Spans(
        [
            Called(SpanKind.Client, "checkout-service", Trace, "00f067aa0ba902b7"),
            Called(SpanKind.Client, "orders-service", "5bf92f3577b34da6a3ce929d0e0e4736", "10f067aa0ba902b7"),
            Called(SpanKind.Client, "   ", Trace, "20f067aa0ba902b7"),
            Called(SpanKind.Internal, "batch-service", Trace, "30f067aa0ba902b7"),
            Called(SpanKind.Client, "late-service", Trace, "00f067aa0ba902b7"),
            Called(SpanKind.Client, "unlinked-service", Trace, null),
            Server(Trace, "00F067AA0BA902B7", null),
            Server(Trace, "00f067aa0ba902b7", "loyalty-batch"),
            Server(Trace, "10f067aa0ba902b7", null),
            Server(Trace, "ffffffffffffffff", " loyalty-batch "),
            Server(Trace, "20f067aa0ba902b7", "loyalty-batch"),
            Server(Trace, "30f067aa0ba902b7", null),
            Server(Trace, null, "   "),
            Server(Trace, null, new string('x', 256)),
        ]);

        var exchanges = spans.Receive(BodyAttributes.Standard()).Exchanges.All;

        Assert.Equal(
            ["checkout-service", "checkout-service", null, "loyalty-batch", "loyalty-batch", null, null, null],
            exchanges.Select(exchange => exchange.Caller?.Value));
        Assert.All(exchanges, exchange => Assert.Equal(Trace, exchange.Trace?.Value));
        Assert.Null(new Span(SpanKind.Server, new SpanAttributes(Read)).Exchange(BodyAttributes.Standard())!.Caller);
    }

    [Fact]
    public void Only_a_server_span_becomes_an_exchange_a_client_span_of_the_same_call_is_ignored()
    {
        var reception = new Spans([new Span(SpanKind.Client, new SpanAttributes(Read)), new Span(SpanKind.Server, new SpanAttributes(Read))])
            .Receive(BodyAttributes.Standard());

        Assert.Equal((1, 1), (reception.Exchanges.Count, reception.Ignored.Count));
    }

    [Fact]
    public void Of_two_caller_headers_that_differ_only_by_case_the_first_in_name_order_names_the_caller()
    {
        var attributes = new Dictionary<string, string>(Read)
        {
            ["http.request.header.foundry-caller"] = "orders-service",
            ["http.request.header.Foundry-Caller"] = "checkout-service",
        };

        var exchange = new Span(SpanKind.Server, new SpanAttributes(attributes)).Exchange(BodyAttributes.Standard());

        Assert.Equal("checkout-service", exchange?.Caller?.Value);
    }

    [Fact]
    public void Span_attributes_are_equal_only_when_each_of_their_values_is()
    {
        var read = new SpanAttributes(Read);

        Assert.Equal(read, new SpanAttributes(new Dictionary<string, string>(Read)));
        Assert.NotEqual(read, new SpanAttributes(new Dictionary<string, string>(Read) { ["url.path"] = "/pastry/Eclair" }));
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

    /// <summary>A span of that kind, of that service, its own span id in that trace when it names one.</summary>
    private static Span Called(SpanKind kind, string service, string trace, string? span)
    {
        var attributes = new Dictionary<string, string> { [SpanAttributes.Service] = service, [SpanAttributes.Trace] = trace };
        if (span is not null)
        {
            attributes[SpanAttributes.SpanId] = span;
        }

        return new Span(kind, new SpanAttributes(attributes));
    }

    /// <summary>A server span of that trace, the child of that span when it names one, its request declaring that caller when it does.</summary>
    private static Span Server(string trace, string? parent, string? declared)
    {
        var attributes = new Dictionary<string, string>(Read) { [SpanAttributes.Trace] = trace };
        if (parent is not null)
        {
            attributes[SpanAttributes.ParentSpanId] = parent;
        }

        if (declared is not null)
        {
            attributes["http.request.header.Foundry-Caller"] = declared;
        }

        return new Span(SpanKind.Server, new SpanAttributes(attributes));
    }
}
