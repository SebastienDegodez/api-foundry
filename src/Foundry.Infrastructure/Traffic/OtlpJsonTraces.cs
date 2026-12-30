using System.Globalization;
using System.Text.Json;
using Foundry.Application.Traffic;
using Foundry.Domain.Traffic;

namespace Foundry.Infrastructure.Traffic;

/// <summary>
/// Reads an OTLP trace export in the JSON encoding of OTLP/HTTP (E2.1), as a Collector's <c>otlphttp</c> exporter with
/// <c>encoding: json</c> sends it: the fields of <c>ExportTraceServiceRequest</c> in lowerCamelCase, a span kind as its
/// number (or, leniently, its name), an <c>intValue</c> as a decimal string or a number, a <c>doubleValue</c> as a number
/// or a string (<c>"NaN"</c>), the identifiers in hexadecimal, left out but the span's <c>traceId</c>, <c>spanId</c> and
/// <c>parentSpanId</c> (E2.9, FR-303).
/// Anti-Corruption Layer: gives the very spans <see cref="OtlpProtobufTraces"/> gives of the same export in protobuf, each
/// as its kind and its attributes written as text, an array of scalars joined with <c>", "</c>, any other nested value
/// left out, the <c>service.name</c> and the <c>service.version</c> of a resource given to each of its spans that does not carry its own (E2.4), the
/// span's <c>traceId</c>, <c>spanId</c> and <c>parentSpanId</c> kept as the attributes <c>trace_id</c>, <c>span_id</c> and
/// <c>parent_span_id</c>, a sender's own attribute of those names dropped (E2.9, FR-303); an identifier that is not text
/// is left out. Walks the UTF-8 bytes (a byte order mark skipped) token by token with
/// <see cref="Utf8JsonReader"/>, never holding the export as a tree, an unknown field skipped, nesting at most
/// <see cref="MostNesting"/> deep, a field name of at most <see cref="LongestName"/> bytes and a string of at most
/// <see cref="LongestString"/> bytes; its spans and attributes are bounded by the bytes read as the protobuf walker
/// bounds them (§11 Innocuité), beyond, <see cref="TracesTooLargeException"/>. Refuses a payload that is not one such
/// JSON export with <see cref="TracesNotReadableException"/>; a lone <c>null</c> holds no span. The caller bounds the
/// payload.
/// </summary>
internal static class OtlpJsonTraces
{
    internal const int MostNesting = 32;
    internal const int LongestName = 50_000;
    internal const int LongestString = 20_000_000;
    private const string Joined = ", ";
    private static readonly Dictionary<string, string> IdentifierFields = new(StringComparer.Ordinal)
    {
        ["traceId"] = SpanAttributes.Trace,
        ["spanId"] = SpanAttributes.SpanId,
        ["parentSpanId"] = SpanAttributes.ParentSpanId,
    };
    private static readonly string[] Kinds =
    [
        "SPAN_KIND_UNSPECIFIED", "SPAN_KIND_INTERNAL", "SPAN_KIND_SERVER", "SPAN_KIND_CLIENT", "SPAN_KIND_PRODUCER",
        "SPAN_KIND_CONSUMER",
    ];

    /// <summary>The spans of the JSON export these bytes hold.</summary>
    public static IReadOnlyList<Span> Spans(ReadOnlyMemory<byte> payload)
    {
        try
        {
            var json = payload.Span;
            if (json.StartsWith((ReadOnlySpan<byte>)[0xEF, 0xBB, 0xBF]))
            {
                json = json[3..];
            }

            var spans = new List<KeptSpan>();
            new Walk(json, spans).Export();
            return [.. spans.Select(span => span.Span())];
        }
        catch (Exception notAnExport) when (notAnExport is JsonException or NotAnExportException or InvalidOperationException or FormatException)
        {
            throw new TracesNotReadableException(notAnExport);
        }
    }

    /// <summary>JSON that is no OTLP export.</summary>
    private sealed class NotAnExportException(string message) : Exception(message);

    /// <summary>The export being read: the reader, and the spans and attributes so far.</summary>
    private ref struct Walk(ReadOnlySpan<byte> json, List<KeptSpan> spans)
    {
        private Utf8JsonReader reader = new(json, new JsonReaderOptions { MaxDepth = MostNesting });
        private long attributes;

        private readonly JsonTokenType Token => reader.TokenType;

        private readonly bool IsNull => Token == JsonTokenType.Null;

        public void Export()
        {
            Advance();
            if (Opened())
            {
                for (var name = NextField(); name is not null; name = NextField())
                {
                    if (name == "resourceSpans" && !IsNull)
                    {
                        Elements();
                        while (NextElement())
                        {
                            ResourceSpans();
                        }
                    }
                    else
                    {
                        reader.Skip();
                    }
                }
            }

            if (reader.Read())
            {
                throw new NotAnExportException("Content after an OTLP export");
            }
        }

        /// <summary>The spans of one resource, given its service whatever the order of its fields.</summary>
        private void ResourceSpans()
        {
            var first = spans.Count;
            var resource = new Dictionary<string, string>(StringComparer.Ordinal);
            if (Opened())
            {
                for (var name = NextField(); name is not null; name = NextField())
                {
                    switch (name)
                    {
                        case "resource" when Opened():
                            for (var field = NextField(); field is not null; field = NextField())
                            {
                                Attributes(field, resource);
                            }

                            break;
                        case "scopeSpans" when !IsNull:
                            Elements();
                            while (NextElement())
                            {
                                ScopeSpan();
                            }

                            break;
                        default:
                            reader.Skip();
                            break;
                    }
                }
            }

            KeptSpan.Serve(spans.Skip(first), resource);
        }

        private void ScopeSpan()
        {
            if (!Opened())
            {
                return;
            }

            for (var name = NextField(); name is not null; name = NextField())
            {
                if (name == "spans" && !IsNull)
                {
                    Elements();
                    while (NextElement())
                    {
                        Span();
                    }
                }
                else
                {
                    reader.Skip();
                }
            }
        }

        private void Span()
        {
            if (spans.Count >= OtlpProtobufTraces.Least + (reader.BytesConsumed / OtlpProtobufTraces.BytesPerSpan))
            {
                throw new TracesTooLargeException("spans");
            }

            var kind = SpanKind.Unspecified;
            var identifiers = new Dictionary<string, string>(StringComparer.Ordinal);
            var texts = new Dictionary<string, string>(StringComparer.Ordinal);
            if (Opened())
            {
                for (var name = NextField(); name is not null; name = NextField())
                {
                    if (name == "kind" && !IsNull)
                    {
                        kind = Kind();
                    }
                    else if (IdentifierFields.TryGetValue(name, out var identifier) && Token == JsonTokenType.String)
                    {
                        identifiers[identifier] = String();
                    }
                    else
                    {
                        Attributes(name, texts);
                    }
                }
            }

            spans.Add(new KeptSpan(kind, KeptSpan.Identified(texts, identifiers)));
        }

        /// <summary>The attributes of this field when it is <c>attributes</c>; any other field skipped.</summary>
        private void Attributes(string field, Dictionary<string, string> texts)
        {
            if (field != "attributes" || IsNull)
            {
                reader.Skip();
                return;
            }

            Elements();
            while (NextElement())
            {
                Attribute(texts);
            }
        }

        private SpanKind Kind() => Token == JsonTokenType.String
            ? OtlpProtobufTraces.Kind(Array.IndexOf(Kinds, String()))
            : OtlpProtobufTraces.Kind(reader.GetInt32());

        private void Attribute(Dictionary<string, string> texts)
        {
            Counted();
            var key = string.Empty;
            string? text = null;
            if (Opened())
            {
                for (var name = NextField(); name is not null; name = NextField())
                {
                    if (name == "key" && !IsNull)
                    {
                        key = Text();
                    }
                    else if (name == "value")
                    {
                        text = Value(arrays: true);
                    }
                    else
                    {
                        reader.Skip();
                    }
                }
            }

            if (text is not null)
            {
                texts.TryAdd(key, text);
            }
        }

        /// <summary>The text of an <c>AnyValue</c>; an array's only at the attribute's level.</summary>
        private string? Value(bool arrays)
        {
            string? text = null;
            if (!Opened())
            {
                return text;
            }

            for (var name = NextField(); name is not null; name = NextField())
            {
                if (IsNull)
                {
                    continue;
                }

                switch (name)
                {
                    case "stringValue":
                        text = Text();
                        break;
                    case "boolValue":
                        text = reader.GetBoolean() ? "true" : "false";
                        break;
                    case "intValue":
                        text = Integer().ToString(CultureInfo.InvariantCulture);
                        break;
                    case "doubleValue":
                        text = Decimal().ToString("R", CultureInfo.InvariantCulture);
                        break;
                    case "arrayValue" when arrays:
                        text = ArrayText();
                        break;
                    default:
                        reader.Skip();
                        break;
                }
            }

            return text;
        }

        /// <summary>The scalar elements of an array joined, each element counted.</summary>
        private string ArrayText()
        {
            var joined = new List<string>();
            if (!Opened())
            {
                return string.Empty;
            }

            for (var name = NextField(); name is not null; name = NextField())
            {
                if (name != "values" || IsNull)
                {
                    reader.Skip();
                    continue;
                }

                Elements();
                while (NextElement())
                {
                    Counted();
                    if (Value(arrays: false) is { } element)
                    {
                        joined.Add(element);
                    }
                }
            }

            return string.Join(Joined, joined);
        }

        private string Text()
        {
            Expect(JsonTokenType.String);
            return String();
        }

        private readonly string String() =>
            reader.ValueSpan.Length > LongestString ? throw new NotAnExportException("A string too long in an OTLP export") : reader.GetString()!;

        /// <summary>An int64, written as a decimal string or as a number.</summary>
        private long Integer() => Token == JsonTokenType.Number
            ? reader.GetInt64()
            : long.TryParse(Text(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var integer)
                ? integer
                : throw new NotAnExportException("Not an int64 in an OTLP export");

        /// <summary>A double, written as a number, or as a string (<c>"NaN"</c>, <c>"Infinity"</c>, <c>"1.5"</c>).</summary>
        private double Decimal() => Token == JsonTokenType.Number
            ? reader.GetDouble()
            : double.TryParse(Text(), NumberStyles.Float, CultureInfo.InvariantCulture, out var number)
                ? number
                : throw new NotAnExportException("Not a double in an OTLP export");

        private void Counted()
        {
            attributes++;
            if (attributes > OtlpProtobufTraces.Least + (reader.BytesConsumed / OtlpProtobufTraces.BytesPerAttribute))
            {
                throw new TracesTooLargeException("attributes");
            }
        }

        /// <summary>Whether the reader is on an object to read the fields of; a <c>null</c> reads as an empty object.</summary>
        private readonly bool Opened()
        {
            if (IsNull)
            {
                return false;
            }

            Expect(JsonTokenType.StartObject);
            return true;
        }

        /// <summary>The name of the next field, the reader on its value; none at the end of the object.</summary>
        private string? NextField()
        {
            Advance();
            if (Token == JsonTokenType.EndObject)
            {
                return null;
            }

            if (reader.ValueSpan.Length > LongestName)
            {
                throw new NotAnExportException("A field name too long in an OTLP export");
            }

            var field = reader.GetString()!;
            Advance();
            return field;
        }

        private readonly void Elements() => Expect(JsonTokenType.StartArray);

        /// <summary>Whether there is another element, the reader on its first token.</summary>
        private bool NextElement()
        {
            Advance();
            return Token != JsonTokenType.EndArray;
        }

        private void Advance()
        {
            if (!reader.Read())
            {
                throw new NotAnExportException("The OTLP export ends early");
            }
        }

        private readonly void Expect(JsonTokenType expected)
        {
            if (Token != expected)
            {
                throw new NotAnExportException("Not an OTLP export: " + Token + " where " + expected);
            }
        }
    }
}
