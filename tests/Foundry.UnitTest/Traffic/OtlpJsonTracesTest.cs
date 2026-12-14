using System.Text;
using Foundry.Application.Traffic;
using Foundry.Domain.Traffic;
using Foundry.Infrastructure.Traffic;

namespace Foundry.UnitTest.Traffic;

/// <summary>
/// The JSON encoding of OTLP read into spans (E2.1): the recorded pastry session, <c>pastry-session.otlp.json</c>, gives
/// the very spans its protobuf encoding gives; untrusted input is refused, never read past its bounds.
/// </summary>
public sealed class OtlpJsonTracesTest
{
    private readonly OtlpTraces reader = new();

    [Fact]
    public void The_recorded_session_in_json_gives_the_spans_its_protobuf_gives()
    {
        var json = reader.Spans(TraceEncoding.Json, Encoding.UTF8.GetBytes(OtlpProtobufTracesTest.PastrySession.Json()));
        var protobuf = reader.Spans(TraceEncoding.Protobuf, OtlpProtobufTracesTest.PastrySession.Payload());

        Assert.Equal(protobuf, json);
        Assert.Equal(
            new Dictionary<SpanKind, int> { [SpanKind.Server] = 12, [SpanKind.Client] = 30 },
            json.GroupBy(span => span.Kind).ToDictionary(kind => kind.Key, kind => kind.Count()));
    }

    [Fact]
    public void Writes_scalars_as_text_joins_arrays_and_leaves_out_nested_values_and_unknown_fields()
    {
        var span = Only("""
            {"resourceSpans":[{"resource":{"attributes":[]},"unknown":{"deep":[1,2,{"x":null}]},
             "scopeSpans":[{"scope":{"name":"tomcat"},"spans":[{"traceId":"4bf92f3577b34da6a3ce929d0e0e4700",
              "kind":"SPAN_KIND_SERVER","flags":1,"attributes":[
               {"key":"text","value":{"stringValue":"Eclair"}},
               {"key":"flag","value":{"boolValue":true}},
               {"key":"status","value":{"intValue":"200"}},
               {"key":"size","value":{"intValue":42}},
               {"key":"price","value":{"doubleValue":3.2}},
               {"key":"ratio","value":{"doubleValue":"NaN"}},
               {"key":"header","value":{"arrayValue":{"values":[{"stringValue":"a"},{"intValue":"1"},
                 {"arrayValue":{"values":[{"stringValue":"nested"}]}},{"kvlistValue":{"values":[]}}]}}},
               {"key":"list","value":{"kvlistValue":{"values":[{"key":"k","value":{"stringValue":"v"}}]}}},
               {"key":"bytes","value":{"bytesValue":"AAE="}},
               {"key":"text","value":{"stringValue":"second"}},
               {"key":"empty","value":null},
               {"value":{"stringValue":"no key"}}
              ]}]}]}]}
            """);

        Assert.Equal(SpanKind.Server, span.Kind);
        Assert.Equal(
            new SpanAttributes(new Dictionary<string, string>
            {
                ["text"] = "Eclair",
                ["flag"] = "true",
                ["status"] = "200",
                ["size"] = "42",
                ["price"] = "3.2",
                ["ratio"] = "NaN",
                ["header"] = "a, 1",
                [""] = "no key",
                [SpanAttributes.Trace] = "4bf92f3577b34da6a3ce929d0e0e4700",
            }),
            span.Attributes);
    }

    [Fact]
    public void Keeps_the_trace_id_text_in_place_of_a_senders_own_attribute_and_leaves_out_any_other_value()
    {
        const string attributes = """
            {"key":"http.request.method","value":{"stringValue":"GET"}},
            {"key":"url.path","value":{"stringValue":"/orders"}},
            {"key":"http.response.status_code","value":{"intValue":200}},
            {"key":"trace_id","value":{"stringValue":"ffffffffffffffffffffffffffffffff"}}
            """;
        var spans = $$"""
            {"resourceSpans":[{"scopeSpans":[{"spans":[
             {"kind":2,"traceId":"4BF92F3577B34DA6A3CE929D0E0E4736","attributes":[{{attributes}}]},
             {"kind":2,"traceId":42,"attributes":[{{attributes}}]},
             {"kind":2,"traceId":{"bytes":[1,2]},"attributes":[{{attributes}}]},
             {"kind":2,"attributes":[{{attributes}}]}]}]}]}
            """;

        var read = reader.Spans(TraceEncoding.Json, Encoding.UTF8.GetBytes(spans));

        Assert.Equal(
            ["4bf92f3577b34da6a3ce929d0e0e4736", null, null, null],
            new Spans(read).Receive(BodyAttributes.Standard()).Exchanges.All.Select(exchange => exchange.Trace?.Value));
    }

    [Fact]
    public void Keeps_the_span_id_and_the_parent_span_id_text_in_place_of_a_senders_own_attributes()
    {
        const string server = """
            {"key":"http.request.method","value":{"stringValue":"GET"}},
            {"key":"url.path","value":{"stringValue":"/orders"}},
            {"key":"http.response.status_code","value":{"intValue":200}},
            {"key":"parent_span_id","value":{"stringValue":"00f067aa0ba902b7"}}
            """;
        const string trace = "\"traceId\":\"4bf92f3577b34da6a3ce929d0e0e4736\"";
        var spans = $$$"""
            {"resourceSpans":[
             {"resource":{"attributes":[{"key":"service.name","value":{"stringValue":"checkout-service"}}]},"scopeSpans":[{"spans":[
              {"kind":3,{{{trace}}},"spanId":"1111111111111111","attributes":[
               {"key":"span_id","value":{"stringValue":"00f067aa0ba902b7"}},{"key":"service.name","value":{"stringValue":"spoofed-service"}}]},
              {"kind":3,{{{trace}}},"spanId":"00F067AA0BA902B7"}]}]},
             {"scopeSpans":[{"spans":[
              {"kind":2,{{{trace}}},"parentSpanId":"00f067aa0ba902b7","attributes":[{{{server}}}]},
              {"kind":2,{{{trace}}},"parentSpanId":42,"attributes":[{{{server}}}]},
              {"kind":2,{{{trace}}},"attributes":[{{{server}}}]}]}]}]}
            """;

        var read = reader.Spans(TraceEncoding.Json, Encoding.UTF8.GetBytes(spans));

        Assert.Equal(
            ["checkout-service", null, null],
            new Spans(read).Receive(BodyAttributes.Standard()).Exchanges.All.Select(exchange => exchange.Caller?.Value));
    }

    [Fact]
    public void Reads_the_kind_as_its_number_or_its_name_and_any_other_as_unspecified()
    {
        var kinds = Enumerable.Range(0, 7).Select(kind => Only("{\"resourceSpans\":[{\"scopeSpans\":[{\"spans\":[{\"kind\":" + kind + "}]}]}]}").Kind);

        Assert.Equal(
            [SpanKind.Unspecified, SpanKind.Internal, SpanKind.Server, SpanKind.Client, SpanKind.Producer, SpanKind.Consumer, SpanKind.Unspecified],
            kinds);
        Assert.Equal(SpanKind.Consumer, Only("{\"resourceSpans\":[{\"scopeSpans\":[{\"spans\":[{\"kind\":\"SPAN_KIND_CONSUMER\"}]}]}]}").Kind);
        Assert.Equal(SpanKind.Unspecified, Only("{\"resourceSpans\":[{\"scopeSpans\":[{\"spans\":[{\"kind\":\"SERVER\"}]}]}]}").Kind);
    }

    [Fact]
    public void An_empty_export_or_null_lists_hold_no_span()
    {
        Assert.Empty(Spans("{}"));
        Assert.Empty(Spans("{\"resourceSpans\":null}"));
        Assert.Empty(Spans("{\"resourceSpans\":[{\"scopeSpans\":[{\"spans\":[]}]}]}"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("{\"resourceSpans\":{}}")]
    [InlineData("{\"resourceSpans\":[1]}")]
    [InlineData("{\"resourceSpans\":[{\"scopeSpans\":[{\"spans\":[{\"kind\":true}]}]}]}")]
    [InlineData("{\"resourceSpans\":[{\"scopeSpans\":[{\"spans\":[{\"attributes\":[{\"key\":1}]}]}]}]}")]
    [InlineData("{\"resourceSpans\":[{\"scopeSpans\":[{\"spans\":[{\"attributes\":[{\"key\":\"k\",\"value\":{\"intValue\":\"x\"}}]}]}]}]}")]
    [InlineData("{\"resourceSpans\":[{\"scopeSpans\":[{\"spans\":[{\"attributes\":[{\"key\":\"k\",\"value\":{\"boolValue\":\"yes\"}}]}]}]}]}")]
    [InlineData("{\"resourceSpans\":[{\"scopeSpans\":[{\"spans\":[{\"attributes\":[{\"key\":\"k\",\"value\":{\"doubleValue\":\"many\"}}]}]}]}]}")]
    [InlineData("{\"resourceSpans\":[{\"scopeSpans\":[{\"spans\":[{\"attributes\":[{\"key\":\"k\",\"value\":{\"stringValue\":5}}]}]}]}]}")]
    [InlineData("{\"resourceSpans\":[{\"scopeSpans\":[{\"spans\":[{\"kind\":2")]
    public void Refuses_what_is_not_an_otlp_json_export(string payload) =>
        Assert.Throws<TracesNotReadableException>(() => Spans(payload));

    [Fact]
    public void Refuses_a_nesting_deeper_than_its_bound()
    {
        var deep = new string('[', OtlpJsonTraces.MostNesting) + new string(']', OtlpJsonTraces.MostNesting);

        Assert.Throws<TracesNotReadableException>(() => Spans("{\"resourceSpans\":[{\"scopeSpans\":[{\"other\":" + deep + "}]}]}"));
    }

    [Fact]
    public void Refuses_more_spans_than_its_bytes_allow()
    {
        var tiny = string.Join(",", Enumerable.Repeat("{}", OtlpProtobufTraces.Least + 500));

        Assert.Throws<TracesTooLargeException>(() => Spans("{\"resourceSpans\":[{\"scopeSpans\":[{\"spans\":[" + tiny + "]}]}]}"));
    }

    [Fact]
    public void Refuses_more_attributes_than_its_bytes_allow_array_elements_counted()
    {
        var tiny = string.Join(",", Enumerable.Repeat("{}", 2 * OtlpProtobufTraces.Least));

        Assert.Throws<TracesTooLargeException>(() => Spans(
            "{\"resourceSpans\":[{\"scopeSpans\":[{\"spans\":[{\"attributes\":[{\"key\":\"k\","
            + "\"value\":{\"arrayValue\":{\"values\":[" + tiny + "]}}}]}]}]}]}"));
    }

    [Fact]
    public void Reads_as_many_spans_as_their_bytes_allow()
    {
        var spans = string.Join(",", Enumerable.Repeat("{\"kind\":2}", OtlpProtobufTraces.Least));

        Assert.Equal(OtlpProtobufTraces.Least, Spans("{\"resourceSpans\":[{\"scopeSpans\":[{\"spans\":[" + spans + "]}]}]}").Count);
    }

    [Fact]
    public void Each_span_takes_the_service_name_of_its_resource_whatever_the_order_of_its_fields()
    {
        static string Span(string more) =>
            "{\"kind\":2,\"attributes\":[{\"key\":\"http.request.method\",\"value\":{\"stringValue\":\"GET\"}},"
            + "{\"key\":\"url.path\",\"value\":{\"stringValue\":\"/orders/A-1\"}},"
            + "{\"key\":\"http.response.status_code\",\"value\":{\"intValue\":\"200\"}}" + more + "]}";
        const string own = ",{\"key\":\"service.name\",\"value\":{\"stringValue\":\"own-svc\"}}";
        const string resource = "\"resource\":{\"attributes\":[{\"key\":\"host.name\",\"value\":{\"stringValue\":\"n\"}},"
            + "{\"key\":\"service.name\",\"value\":{\"stringValue\":\"orders-svc\"}}]}";
        var json = "{\"resourceSpans\":[{\"scopeSpans\":[{\"spans\":[" + Span("") + "," + Span(own)
            + "]}]," + resource + "},{\"scopeSpans\":[{\"spans\":[" + Span("") + "]}]}]}";

        Assert.Equal(
            ["orders-svc", "own-svc", "-"],
            new Spans(Spans(json)).Receive(BodyAttributes.Standard()).Exchanges.All.Select(exchange => exchange.Flow.Service?.Value ?? "-"));
    }

    [Theory]
    [InlineData("\"a\\ud83d\"")]
    [InlineData("\"a\u00e9\"", false)]
    public void Refuses_a_string_that_is_no_unicode_text(string value, bool refused = true)
    {
        var json = "{\"resourceSpans\":[{\"scopeSpans\":[{\"spans\":[{\"attributes\":[{\"key\":\"k\",\"value\":{\"stringValue\":" + value + "}}]}]}]}]}";

        if (refused)
        {
            Assert.Throws<TracesNotReadableException>(() => Spans(json));
        }
        else
        {
            Assert.Single(Spans(json));
        }
    }

    [Fact]
    public void Refuses_a_string_that_is_no_utf8()
    {
        Assert.Throws<TracesNotReadableException>(() => reader.Spans(TraceEncoding.Json, Attribute("{\"stringValue\":\"a", [0xC0, 0x80], "b\"}")));
        Assert.Throws<TracesNotReadableException>(() => reader.Spans(TraceEncoding.Json, Attribute("{\"stringValue\":\"a", [0xED, 0xA0, 0x80], "\"}")));
    }

    [Theory]
    [InlineData("3.2", "3.2")]
    [InlineData("200.0", "200")]
    [InlineData("1e21", "1E+21")]
    [InlineData("\"NaN\"", "NaN")]
    [InlineData("\"-Infinity\"", "-Infinity")]
    public void Writes_a_double_as_its_shortest_round_trip_text(string number, string text) =>
        Assert.Equal(
            new SpanAttributes(new Dictionary<string, string> { ["k"] = text }),
            Only("{\"resourceSpans\":[{\"scopeSpans\":[{\"spans\":[{\"attributes\":[{\"key\":\"k\",\"value\":{\"doubleValue\":"
                + number + "}}]}]}]}]}").Attributes);

    [Fact]
    public void Bounds_a_field_name()
    {
        string Named(string name) => "{\"resourceSpans\":[{\"scopeSpans\":[{\"spans\":[{\"" + name + "\":1}]}]}]}";

        Assert.Single(Spans(Named(new string('n', OtlpJsonTraces.LongestName))));
        Assert.Throws<TracesNotReadableException>(() => Spans(Named(new string('n', OtlpJsonTraces.LongestName + 1))));
    }

    [Fact]
    public void A_root_null_holds_no_span_and_reads_with_a_byte_order_mark() =>
        Assert.Empty(reader.Spans(TraceEncoding.Json, new byte[] { 0xEF, 0xBB, 0xBF, (byte)'n', (byte)'u', (byte)'l', (byte)'l' }));

    [Theory]
    [InlineData("null garbage")]
    [InlineData("nullgarbage")]
    [InlineData("{} {}")]
    public void Refuses_what_follows_the_export(string json) =>
        Assert.Throws<TracesNotReadableException>(() => Spans(json));

    private static byte[] Attribute(string before, byte[] raw, string after) =>
        [.. Encoding.UTF8.GetBytes("{\"resourceSpans\":[{\"scopeSpans\":[{\"spans\":[{\"attributes\":[{\"key\":\"k\",\"value\":" + before), .. raw,
            .. Encoding.UTF8.GetBytes(after + "}]}]}]}]}")];

    private Span OnlyOf(byte[] json) => Assert.Single(reader.Spans(TraceEncoding.Json, json));

    private IReadOnlyList<Span> Spans(string json) => reader.Spans(TraceEncoding.Json, Encoding.UTF8.GetBytes(json));

    private Span Only(string json) => Assert.Single(Spans(json));
}
