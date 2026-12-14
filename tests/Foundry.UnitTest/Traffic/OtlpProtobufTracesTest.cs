using System.Text.RegularExpressions;
using Foundry.Application.Traffic;
using Foundry.Domain.Traffic;
using Foundry.Infrastructure.Traffic;
using Google.Protobuf;
using OpenTelemetry.Proto.Collector.Trace.V1;
using OpenTelemetry.Proto.Common.V1;
using OpenTelemetry.Proto.Resource.V1;
using OpenTelemetry.Proto.Trace.V1;
using Span = Foundry.Domain.Traffic.Span;
using SpanKind = Foundry.Domain.Traffic.SpanKind;
using OtlpSpan = OpenTelemetry.Proto.Trace.V1.Span;
using OtlpSpanKind = OpenTelemetry.Proto.Trace.V1.Span.Types.SpanKind;

namespace Foundry.UnitTest.Traffic;

/// <summary>
/// The OTLP protobuf encoding read into spans (E2.1, E2.7), with the recorded traces of a pastry session,
/// <c>pastry-session.otlp.json</c> (linked from tests/Resources): 12 HTTP server spans of API Pastry, 11 carrying their
/// response body under the alias <c>response_body</c>, and 30 database query spans.
/// </summary>
public sealed partial class OtlpProtobufTracesTest
{
    [Fact]
    public void The_recorded_session_gives_twelve_server_spans_and_thirty_database_spans()
    {
        var spans = Spans(PastrySession.Payload());

        Assert.Equal(
            new Dictionary<SpanKind, int> { [SpanKind.Server] = 12, [SpanKind.Client] = 30 },
            spans.GroupBy(span => span.Kind).ToDictionary(kind => kind.Key, kind => kind.Count()));

        var reception = new Spans(spans).Receive(BodyAttributes.WithAliases(["request_body"], ["response_body"]));
        Assert.Equal((12, 30, 1L), (reception.Exchanges.Count, reception.Ignored.Count, reception.Exchanges.IncompleteCount));
        var millefeuille = reception.Exchanges.All.First();
        Assert.Equal("GET /pastry/Millefeuille 200",
            millefeuille.Request.Line.Method.Value + " " + millefeuille.Request.Line.Target.Path + " " + millefeuille.Response.Status.Value);
        Assert.Equal("application/json", millefeuille.Response.Message.Headers.Values["content-type"]);
        Assert.Equal(
            "{\"name\":\"Millefeuille\",\"description\":\"Delicieux Millefeuille\",\"size\":\"L\",\"price\":4.5,\"status\":\"available\"}",
            millefeuille.Response.Message.Body?.Content);
    }

    [Fact]
    public void Writes_scalars_as_text_joins_arrays_and_leaves_out_nested_values()
    {
        var request = Export(new OtlpSpan
        {
            Kind = OtlpSpanKind.Server,
            Attributes =
            {
                Attribute("http.request.method", new AnyValue { StringValue = "GET" }),
                Attribute("http.response.status_code", new AnyValue { IntValue = 200 }),
                Attribute("url.path", new AnyValue { StringValue = "/pastry" }),
                Attribute("http.request.header.accept", new AnyValue
                {
                    ArrayValue = new ArrayValue
                    {
                        Values =
                        {
                            new AnyValue { StringValue = "application/json" },
                            new AnyValue { BoolValue = true },
                            new AnyValue { DoubleValue = 0.5 },
                            new AnyValue { ArrayValue = new ArrayValue() },
                        },
                    },
                }),
                Attribute("nested", new AnyValue { KvlistValue = new KeyValueList() }),
                Attribute("url.path", new AnyValue { StringValue = "/second" }),
            },
        });

        var exchange = new Spans(Spans(request.ToByteArray())).Receive(BodyAttributes.Standard()).Exchanges.All.First();

        Assert.Equal("/pastry", exchange.Request.Line.Target.Path);
        Assert.Equal(new Dictionary<string, string> { ["accept"] = "application/json, true, 0.5" }, exchange.Request.Message.Headers.Values);
    }

    [Fact]
    public void Keeps_the_trace_id_of_sixteen_bytes_as_hexadecimal_in_place_of_a_senders_own_attribute()
    {
        var server = new OtlpSpan
        {
            Kind = OtlpSpanKind.Server,
            Attributes =
            {
                Attribute("http.request.method", new AnyValue { StringValue = "GET" }),
                Attribute("url.path", new AnyValue { StringValue = "/orders" }),
                Attribute("http.response.status_code", new AnyValue { IntValue = 200 }),
                Attribute(SpanAttributes.Trace, new AnyValue { StringValue = "ffffffffffffffffffffffffffffffff" }),
            },
        };
        var sixteen = Convert.FromHexString("4BF92F3577B34DA6A3CE929D0E0E4736");
        var request = new ExportTraceServiceRequest
        {
            ResourceSpans =
            {
                new ResourceSpans
                {
                    ScopeSpans =
                    {
                        new ScopeSpans
                        {
                            Spans =
                            {
                                WithTrace(server, sixteen),
                                WithTrace(server, [1, 2, 3, 4, 5, 6, 7, 8]),
                                WithTrace(server, new byte[16]),
                                server,
                            },
                        },
                    },
                },
            },
        };

        var spans = Spans(request.ToByteArray());

        Assert.Equal(
            ["4bf92f3577b34da6a3ce929d0e0e4736", null, null, null],
            new Spans(spans).Receive(BodyAttributes.Standard()).Exchanges.All.Select(exchange => exchange.Trace?.Value));
    }

    [Fact]
    public void Keeps_the_span_id_and_the_parent_span_id_of_eight_bytes_as_hexadecimal_in_place_of_a_senders_own_attributes()
    {
        var trace = ByteString.CopyFrom(Convert.FromHexString("4BF92F3577B34DA6A3CE929D0E0E4736"));
        var eight = Convert.FromHexString("00F067AA0BA902B7");
        var spoofed = new OtlpSpan
        {
            Kind = OtlpSpanKind.Client,
            TraceId = trace,
            SpanId = ByteString.CopyFrom(Convert.FromHexString("1111111111111111")),
            Attributes =
            {
                Attribute(SpanAttributes.SpanId, new AnyValue { StringValue = "00f067aa0ba902b7" }),
                Attribute("service.name", new AnyValue { StringValue = "spoofed-service" }),
            },
        };
        var client = new OtlpSpan { Kind = OtlpSpanKind.Client, TraceId = trace, SpanId = ByteString.CopyFrom(eight) };
        var server = new OtlpSpan
        {
            Kind = OtlpSpanKind.Server,
            TraceId = trace,
            Attributes =
            {
                Attribute("http.request.method", new AnyValue { StringValue = "GET" }),
                Attribute("url.path", new AnyValue { StringValue = "/orders" }),
                Attribute("http.response.status_code", new AnyValue { IntValue = 200 }),
                Attribute(SpanAttributes.ParentSpanId, new AnyValue { StringValue = "00f067aa0ba902b7" }),
            },
        };
        var request = new ExportTraceServiceRequest
        {
            ResourceSpans =
            {
                new ResourceSpans
                {
                    Resource = new Resource { Attributes = { Attribute("service.name", new AnyValue { StringValue = "checkout-service" }) } },
                    ScopeSpans = { new ScopeSpans { Spans = { spoofed, client } } },
                },
                new ResourceSpans
                {
                    ScopeSpans = { new ScopeSpans { Spans = { WithParent(server, eight), WithParent(server, [1, 2, 3, 4]), server } } },
                },
            },
        };

        var spans = Spans(request.ToByteArray());

        // The client that only claims the span id in an attribute is not the parent: its own span id replaces the claim.
        Assert.Equal(
            ["checkout-service", null, null],
            new Spans(spans).Receive(BodyAttributes.Standard()).Exchanges.All.Select(exchange => exchange.Caller?.Value));
    }

    [Fact]
    public void Each_span_takes_the_service_name_of_its_resource_whatever_the_order_of_its_fields()
    {
        var server = new OtlpSpan
        {
            Kind = OtlpSpanKind.Server,
            Attributes =
            {
                Attribute("http.request.method", new AnyValue { StringValue = "GET" }),
                Attribute("url.path", new AnyValue { StringValue = "/orders/A-1" }),
                Attribute("http.response.status_code", new AnyValue { IntValue = 200 }),
                Attribute("server.address", new AnyValue { StringValue = "orders.local" }),
            },
        };
        var named = server.Clone();
        named.Attributes.Add(Attribute("service.name", new AnyValue { StringValue = "own-svc" }));
        var resource = new Resource
        {
            Attributes =
            {
                Attribute("host.name", new AnyValue { StringValue = "node-1" }),
                Attribute("service.name", new AnyValue { StringValue = "orders-svc" }),
            },
        };
        // The resource written after the spans: two ResourceSpans messages concatenated merge into one on the wire.
        byte[] resourceLast =
        [
            .. new ResourceSpans { ScopeSpans = { new ScopeSpans { Spans = { server, named } } } }.ToByteArray(),
            .. new ResourceSpans { Resource = resource }.ToByteArray(),
        ];
        using var export = new MemoryStream();
        var output = new CodedOutputStream(export);
        output.WriteTag(1, WireFormat.WireType.LengthDelimited);
        output.WriteBytes(ByteString.CopyFrom(resourceLast));
        output.WriteTag(1, WireFormat.WireType.LengthDelimited);
        output.WriteBytes(new ResourceSpans { ScopeSpans = { new ScopeSpans { Spans = { server } } } }.ToByteString());
        output.Flush();

        Assert.Equal(
            ["orders-svc orders.local", "own-svc orders.local", "- orders.local"],
            new Spans(Spans(export.ToArray())).Receive(BodyAttributes.Standard()).Exchanges.All
                .Select(exchange => (exchange.Flow.Service?.Value ?? "-") + " " + (exchange.Flow.Host?.Value ?? "-")));
    }

    [Fact]
    public void Reads_every_kind_of_span() =>
        Assert.Equal(
            [SpanKind.Unspecified, SpanKind.Internal, SpanKind.Server, SpanKind.Client, SpanKind.Producer, SpanKind.Consumer, SpanKind.Unspecified],
            Spans(Export([0, 1, 2, 3, 4, 5, 9])).Select(span => span.Kind));

    [Fact]
    public void Refuses_what_is_not_an_otlp_export() =>
        Assert.Throws<TracesNotReadableException>(() => Spans("{\"resourceSpans\": []}"u8.ToArray()));

    [Fact]
    public void Refuses_a_group_and_an_unmatched_end_of_group()
    {
        Assert.Throws<TracesNotReadableException>(() => Spans([0x0C]));
        var endInASpan = Export(new OtlpSpan { Kind = OtlpSpanKind.Server }).ToByteArray();
        // the span's kind field (0x30 0x02) becomes the end of a group (0x34 0x02)
        endInASpan[^2] = 0x34;
        Assert.Throws<TracesNotReadableException>(() => Spans(endInASpan));
    }

    [Fact]
    public void Keeps_a_scalar_value_followed_by_a_field_it_leaves_out()
    {
        // field 15, a varint 1, unknown to AnyValue
        var value = AnyValue.Parser.ParseFrom([.. new AnyValue { StringValue = "kept" }.ToByteArray(), 0x78, 0x01]);
        var export = Export(new OtlpSpan { Attributes = { Attribute("name", value) } }).ToByteArray();

        Assert.Equal(new SpanAttributes(new Dictionary<string, string> { ["name"] = "kept" }), Spans(export)[0].Attributes);
    }

    // An array nested in an array is skipped, never read: however deep, no recursion
    [Fact]
    public void Skips_an_array_nested_in_an_array_however_deep()
    {
        var nested = new AnyValue { StringValue = "bottom" };
        for (var depth = 0; depth < 500; depth++)
        {
            nested = new AnyValue { ArrayValue = new ArrayValue { Values = { nested } } };
        }

        var deep = new AnyValue { ArrayValue = new ArrayValue { Values = { new AnyValue { IntValue = 7 }, nested } } };
        var export = Export(new OtlpSpan { Attributes = { Attribute("deep", deep) } }).ToByteArray();

        Assert.Equal(new SpanAttributes(new Dictionary<string, string> { ["deep"] = "7" }), Spans(export)[0].Attributes);
    }

    // §11 Innocuité, AC-01: a Collector's default batch, 8 192 spans of 15 attributes, is read whole
    [Fact]
    public void Reads_a_default_collector_batch()
    {
        string[] names =
        [
            "http.request.method", "url.path", "url.query", "url.scheme", "http.response.status_code", "server.address",
            "server.port", "client.address", "user_agent.original", "http.route", "network.protocol.version",
            "http.request.header.accept", "http.request.header.content-type", "http.response.header.content-type",
            "http.request.body.size",
        ];
        var scope = new ScopeSpans();
        for (var index = 0; index < 8_192; index++)
        {
            var span = new OtlpSpan { Kind = OtlpSpanKind.Server, Name = "GET" };
            span.Attributes.AddRange(names.Select(name => Attribute(name, new AnyValue { StringValue = "x" })));
            scope.Spans.Add(span);
        }

        var batch = new ExportTraceServiceRequest { ResourceSpans = { new ResourceSpans { ScopeSpans = { scope } } } }.ToByteArray();

        Assert.Equal(8_192, Spans(batch).Count);
    }

    // §11 Innocuité: spans and attributes bounded by the bytes read
    [Fact]
    public void Refuses_more_spans_than_its_bytes_allow()
    {
        Assert.Equal(OtlpProtobufTraces.Least, Spans(Export(Enumerable.Repeat(2, OtlpProtobufTraces.Least))).Count);

        var empty = Export(Enumerable.Repeat(2, 200_000));
        var refused = Assert.Throws<TracesTooLargeException>(() => Spans(empty));
        Assert.Equal("spans", refused.What);
    }

    [Fact]
    public void Refuses_more_attributes_than_its_bytes_allow()
    {
        var value = new AnyValue { StringValue = "v" };
        var tiny = new OtlpSpan();
        tiny.Attributes.AddRange(Enumerable.Range(0, 300_000).Select(_ => Attribute("k", value)));
        var export = Export(tiny).ToByteArray();

        var refused = Assert.Throws<TracesTooLargeException>(() => Spans(export));
        Assert.Equal("attributes", refused.What);
    }

    [Fact]
    public void Counts_the_elements_of_an_array_as_attributes()
    {
        var elements = new ArrayValue();
        elements.Values.AddRange(Enumerable.Range(0, 300_000).Select(_ => new AnyValue { StringValue = "v" }));
        var export = Export(new OtlpSpan { Attributes = { Attribute("huge", new AnyValue { ArrayValue = elements }) } }).ToByteArray();

        Assert.Throws<TracesTooLargeException>(() => Spans(export));
    }

    private static ExportTraceServiceRequest Export(OtlpSpan span) =>
        new() { ResourceSpans = { new ResourceSpans { ScopeSpans = { new ScopeSpans { Spans = { span } } } } } };

    private static byte[] Export(IEnumerable<int> kinds)
    {
        var scope = new ScopeSpans();
        scope.Spans.AddRange(kinds.Select(kind => new OtlpSpan { Kind = (OtlpSpanKind)kind }));
        return new ExportTraceServiceRequest { ResourceSpans = { new ResourceSpans { ScopeSpans = { scope } } } }.ToByteArray();
    }

    private static OtlpSpan WithTrace(OtlpSpan span, byte[] trace)
    {
        var traced = span.Clone();
        traced.TraceId = ByteString.CopyFrom(trace);
        return traced;
    }

    private static OtlpSpan WithParent(OtlpSpan span, byte[] parent)
    {
        var child = span.Clone();
        child.ParentSpanId = ByteString.CopyFrom(parent);
        return child;
    }

    private static KeyValue Attribute(string key, AnyValue value) => new() { Key = key, Value = value };

    private static IReadOnlyList<Span> Spans(byte[] payload) => OtlpProtobufTraces.Spans(payload);

    /// <summary>The recorded session.</summary>
    internal static partial class PastrySession
    {
        /// <summary>
        /// The recorded session in protobuf: OTLP writes its ids in hexadecimal in JSON, where protobuf's own JSON mapping
        /// reads bytes in base64, so they are translated first.
        /// </summary>
        public static byte[] Payload() =>
            JsonParser.Default.Parse<ExportTraceServiceRequest>(Identifier().Replace(Json(), found =>
                "\"" + found.Groups[1].Value + "\":\"" + Convert.ToBase64String(Convert.FromHexString(found.Groups[2].Value)) + "\""))
                .ToByteArray();

        /// <summary>The recorded session, as the JSON encoding of OTLP writes it.</summary>
        public static string Json() =>
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Traffic", "reference", "pastry-session", "pastry-session.otlp.json"));

        [GeneratedRegex("\"(traceId|spanId|parentSpanId)\":\\s*\"([0-9a-f]*)\"")]
        private static partial Regex Identifier();
    }
}
