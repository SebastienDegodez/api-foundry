using System.Globalization;
using System.Text;
using System.Text.Json;
using Foundry.Application.Traffic;
using Foundry.Domain.Traffic;

namespace Foundry.Infrastructure.Traffic;

/// <summary>
/// Reads an OTLP trace export in the JSON encoding of OTLP/HTTP (E2.1), as a Collector's <c>otlphttp</c> exporter with
/// <c>encoding: json</c> sends it: the fields of <c>ExportTraceServiceRequest</c> in lowerCamelCase, a span kind as its
/// number (or, leniently, its name), an <c>intValue</c> as a decimal string or a number, the identifiers in hexadecimal,
/// left out but the span's <c>traceId</c> (E2.9). Anti-Corruption Layer: gives the very spans
/// <see cref="OtlpProtobufTraces"/> gives of the same export in protobuf, each as its kind and its attributes written as
/// text, an array of scalars joined with <c>", "</c>, any other nested value left out, the <c>service.name</c> of a
/// resource given to each of its spans that does not carry its own (E2.4), the span's <c>traceId</c> kept as the
/// attribute <c>trace_id</c>, a sender's own attribute of that name dropped (E2.9); a <c>traceId</c> that is not text is
/// left out. Walks the bytes token by token with <see cref="Utf8JsonReader"/> (the Java walk used Jackson's streaming
/// parser), never holding the export as a tree, an unknown field skipped unread, nesting at most
/// <see cref="MostNesting"/> deep, a number of at most 400 digits and a field name of at most 50 000 characters (the
/// constraints the Java parser applied); its spans and attributes are bounded by the bytes read as the protobuf walker
/// bounds them (§11 Innocuité), beyond, <see cref="TracesTooLargeException"/>. As Jackson did, it reads UTF-8, with or
/// without its byte order mark, and UTF-16 or UTF-32, told by their byte order mark or their zero bytes; the bytes read
/// of such a text are unknown, counted as none. Refuses a payload that is not such an export with
/// <see cref="TracesNotReadableException"/>. The caller bounds the payload.
/// </summary>
public static class OtlpJsonTraces
{
    internal const int MostNesting = 32;
    private const int LongestNumber = 400;
    private const int LongestName = 50_000;
    private const string Joined = ", ";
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
            var (json, offset) = Utf8(payload);
            var spans = new List<KeptSpan>();
            var walk = new Walk(json.Span, offset, spans);
            walk.Export();
            return [.. spans.Select(span => span.Span())];
        }
        catch (Exception notAnExport) when (notAnExport is JsonException or NotAnExportException or InvalidOperationException
            or DecoderFallbackException or FormatException or OverflowException)
        {
            throw new TracesNotReadableException(notAnExport);
        }
    }

    /// <summary>
    /// The payload as UTF-8 and where its first byte stands in the bytes read: past a UTF-8 byte order mark, or unknown
    /// (<c>-1</c>) for a payload transcoded from UTF-16 or UTF-32, after Jackson's <c>ByteSourceJsonBootstrapper</c>.
    /// </summary>
    private static (ReadOnlyMemory<byte> Json, long Offset) Utf8(ReadOnlyMemory<byte> payload)
    {
        var bytes = payload.Span;
        var encoding = bytes.Length >= 4 ? FromQuad(payload) : bytes.Length >= 2 ? FromUtf16((bytes[0] << 8) | bytes[1]) : null;
        if (encoding is { } transcoded)
        {
            return (Encoding.UTF8.GetBytes(transcoded.Decoding.GetString(bytes[transcoded.Skipped..])), -1);
        }

        return bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF ? (payload[3..], 3) : (payload, 0);
    }

    /// <summary>The encoding four first bytes tell, and the bytes of its byte order mark; none for UTF-8.</summary>
    private static (Encoding Decoding, int Skipped)? FromQuad(ReadOnlyMemory<byte> payload)
    {
        var bytes = payload.Span;
        var quad = (uint)((bytes[0] << 24) | (bytes[1] << 16) | (bytes[2] << 8) | bytes[3]);
        return quad switch
        {
            0x0000FEFF => (Utf32(bigEndian: true), 4),
            0xFFFE0000 => (Utf32(bigEndian: false), 4),
            0x0000FFFE or 0xFEFF0000 => throw new NotAnExportException("Unsupported UCS-4 endianness"),
            _ when quad >> 16 == 0xFEFF => (new UnicodeEncoding(bigEndian: true, byteOrderMark: false), 2),
            _ when quad >> 16 == 0xFFFE => (new UnicodeEncoding(bigEndian: false, byteOrderMark: false), 2),
            _ when quad >> 8 == 0xEFBBBF => null,
            _ when quad >> 8 == 0 => (Utf32(bigEndian: true), 0),
            _ when (quad & 0x00FFFFFF) == 0 => (Utf32(bigEndian: false), 0),
            _ when (quad & ~0x00FF0000u) == 0 || (quad & ~0x0000FF00u) == 0 => throw new NotAnExportException("Unsupported UCS-4 endianness"),
            _ => FromUtf16((int)(quad >> 16)),
        };
    }

    private static (Encoding Decoding, int Skipped)? FromUtf16(int first) =>
        (first & 0xFF00) == 0 ? (new UnicodeEncoding(bigEndian: true, byteOrderMark: false), 0)
        : (first & 0x00FF) == 0 ? (new UnicodeEncoding(bigEndian: false, byteOrderMark: false), 0)
        : null;

    private static UTF32Encoding Utf32(bool bigEndian) => new(bigEndian, byteOrderMark: false, throwOnInvalidCharacters: true);

    /// <summary>JSON that is no OTLP export: what Jackson's <c>IOException</c> said.</summary>
    private sealed class NotAnExportException(string message) : Exception(message);

    /// <summary>The export being read: the reader, and the spans and attributes so far.</summary>
    private ref struct Walk
    {
        private readonly List<KeptSpan> spans;
        private readonly long offset;
        private Utf8JsonReader reader;
        private long attributes;

        public Walk(ReadOnlySpan<byte> json, long offset, List<KeptSpan> spans)
        {
            reader = new Utf8JsonReader(json, new JsonReaderOptions { MaxDepth = MostNesting });
            this.offset = offset;
            this.spans = spans;
        }

        private readonly JsonTokenType Token => reader.TokenType;

        private readonly bool IsNull => Token == JsonTokenType.Null;

        public void Export()
        {
            if (!reader.Read())
            {
                throw new NotAnExportException("No content in an OTLP export");
            }

            Checked();
            if (!Opened())
            {
                return;
            }

            for (var name = NextField(); name is not null; name = NextField())
            {
                if (IsNull)
                {
                    continue;
                }

                if (name == "resourceSpans")
                {
                    Elements();
                    while (NextElement())
                    {
                        ResourceSpans();
                    }

                    continue;
                }

                SkipChildren();
            }
        }

        /// <summary>The spans of one resource, given its <c>service.name</c> whatever the order of its fields.</summary>
        private void ResourceSpans()
        {
            var first = spans.Count;
            var resource = new Dictionary<string, string>(StringComparer.Ordinal);
            if (Opened())
            {
                for (var name = NextField(); name is not null; name = NextField())
                {
                    if (IsNull)
                    {
                        continue;
                    }

                    if (name == "resource")
                    {
                        Resource(resource);
                        continue;
                    }

                    if (name == "scopeSpans")
                    {
                        ScopeSpans();
                        continue;
                    }

                    SkipChildren();
                }
            }

            KeptSpan.Serve(spans.Skip(first), resource);
        }

        private void Resource(Dictionary<string, string> resource)
        {
            if (!Opened())
            {
                return;
            }

            for (var name = NextField(); name is not null; name = NextField())
            {
                if (IsNull)
                {
                    continue;
                }

                if (name == "attributes")
                {
                    Elements();
                    while (NextElement())
                    {
                        Attribute(resource);
                    }

                    continue;
                }

                SkipChildren();
            }
        }

        private void ScopeSpans()
        {
            Elements();
            while (NextElement())
            {
                ScopeSpan();
            }
        }

        private void ScopeSpan()
        {
            if (!Opened())
            {
                return;
            }

            for (var name = NextField(); name is not null; name = NextField())
            {
                if (IsNull)
                {
                    continue;
                }

                if (name == "spans")
                {
                    Elements();
                    while (NextElement())
                    {
                        Span();
                    }

                    continue;
                }

                SkipChildren();
            }
        }

        private void Span()
        {
            if (spans.Count >= OtlpProtobufTraces.Least + (BytesRead() / OtlpProtobufTraces.BytesPerSpan))
            {
                throw new TracesTooLargeException("spans");
            }

            var kind = SpanKind.Unspecified;
            string? trace = null;
            var texts = new Dictionary<string, string>(StringComparer.Ordinal);
            if (Opened())
            {
                for (var name = NextField(); name is not null; name = NextField())
                {
                    if (IsNull)
                    {
                        continue;
                    }

                    if (name == "kind")
                    {
                        kind = Kind();
                        continue;
                    }

                    if (name == "traceId" && Token == JsonTokenType.String)
                    {
                        trace = reader.GetString();
                        continue;
                    }

                    if (name == "attributes")
                    {
                        Elements();
                        while (NextElement())
                        {
                            Attribute(texts);
                        }

                        continue;
                    }

                    SkipChildren();
                }
            }

            spans.Add(new KeptSpan(kind, KeptSpan.Traced(texts, trace)));
        }

        private readonly SpanKind Kind()
        {
            if (Token == JsonTokenType.String)
            {
                return OtlpProtobufTraces.Kind(Array.IndexOf(Kinds, reader.GetString()));
            }

            ExpectInteger();
            return reader.TryGetInt32(out var kind) ? OtlpProtobufTraces.Kind(kind) : throw new NotAnExportException("Not an int in an OTLP export");
        }

        private void Attribute(Dictionary<string, string> texts)
        {
            Counted();
            var key = string.Empty;
            string? text = null;
            if (Opened())
            {
                for (var name = NextField(); name is not null; name = NextField())
                {
                    if (IsNull)
                    {
                        continue;
                    }

                    if (name == "key")
                    {
                        Expect(JsonTokenType.String);
                        key = reader.GetString()!;
                        continue;
                    }

                    if (name == "value")
                    {
                        text = Value(arrays: true);
                        continue;
                    }

                    SkipChildren();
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

                if (name == "arrayValue" && arrays)
                {
                    text = ArrayText();
                    continue;
                }

                var scalar = Scalar(name);
                if (scalar is null)
                {
                    SkipChildren();
                    continue;
                }

                text = scalar;
            }

            return text;
        }

        private readonly string? Scalar(string field) => field switch
        {
            "stringValue" => Text(),
            "boolValue" => Boolean() ? "true" : "false",
            "intValue" => Integer().ToString(CultureInfo.InvariantCulture),
            "doubleValue" => JavaNumbers.Text(Decimal()),
            _ => null,
        };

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
                if (IsNull)
                {
                    continue;
                }

                if (name == "values")
                {
                    Elements();
                    while (NextElement())
                    {
                        Counted();
                        if (Value(arrays: false) is { } element)
                        {
                            joined.Add(element);
                        }
                    }

                    continue;
                }

                SkipChildren();
            }

            return string.Join(Joined, joined);
        }

        private readonly string Text()
        {
            Expect(JsonTokenType.String);
            return reader.GetString()!;
        }

        private readonly bool Boolean() => Token switch
        {
            JsonTokenType.True => true,
            JsonTokenType.False => false,
            _ => throw new NotAnExportException("Not a boolean in an OTLP export"),
        };

        /// <summary>An int64, written as a decimal string or as a number.</summary>
        private readonly long Integer()
        {
            if (Token == JsonTokenType.Number && IsInteger())
            {
                return reader.TryGetInt64(out var integer) ? integer : throw new NotAnExportException("Not a long in an OTLP export");
            }

            return JavaNumbers.ParseLong(Text()) ?? throw new NotAnExportException("Not an int64 in an OTLP export");
        }

        /// <summary>A double, written as a number, or as a string (<c>"NaN"</c>, <c>"1.5"</c>).</summary>
        private readonly double Decimal()
        {
            if (Token == JsonTokenType.Number)
            {
                return double.Parse(Encoding.UTF8.GetString(reader.ValueSpan), NumberStyles.Float, CultureInfo.InvariantCulture);
            }

            return JavaNumbers.ParseDouble(Text()) ?? throw new NotAnExportException("Not a double in an OTLP export");
        }

        private void Counted()
        {
            attributes++;
            if (attributes > OtlpProtobufTraces.Least + (BytesRead() / OtlpProtobufTraces.BytesPerAttribute))
            {
                throw new TracesTooLargeException("attributes");
            }
        }

        /// <summary>The bytes read so far, as Jackson's byte offset; none when unknown.</summary>
        private readonly long BytesRead() => offset < 0 ? 0 : offset + reader.BytesConsumed;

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

            var name = reader.GetString()!;
            Advance();
            return name;
        }

        private readonly void Elements() => Expect(JsonTokenType.StartArray);

        /// <summary>Whether there is another element, the reader on its first token.</summary>
        private bool NextElement()
        {
            Advance();
            return Token != JsonTokenType.EndArray;
        }

        /// <summary>Skips the value the reader is on, every token of it read and checked.</summary>
        private void SkipChildren()
        {
            if (Token is not (JsonTokenType.StartObject or JsonTokenType.StartArray))
            {
                return;
            }

            var depth = reader.CurrentDepth;
            do
            {
                Advance();
            }
            while (reader.CurrentDepth != depth || Token is not (JsonTokenType.EndObject or JsonTokenType.EndArray));
        }

        private void Advance()
        {
            if (!reader.Read())
            {
                throw new NotAnExportException("The OTLP export ends early");
            }

            Checked();
        }

        /// <summary>The constraints the Java parser applied to each token: numbers of at most 400 digits, names of at most 50 000 characters.</summary>
        private readonly void Checked()
        {
            if (Token == JsonTokenType.Number && Digits(reader.ValueSpan) > LongestNumber)
            {
                throw new NotAnExportException("Number length exceeds the maximum allowed");
            }

            if (Token == JsonTokenType.PropertyName && Length() > LongestName && reader.GetString()!.Length > LongestName)
            {
                throw new NotAnExportException("Name length exceeds the maximum allowed");
            }
        }

        private static int Digits(ReadOnlySpan<byte> number)
        {
            var digits = 0;
            foreach (var character in number)
            {
                digits += character is >= (byte)'0' and <= (byte)'9' ? 1 : 0;
            }

            return digits;
        }

        private readonly int Length() => reader.HasValueSequence ? (int)reader.ValueSequence.Length : reader.ValueSpan.Length;

        private readonly bool IsInteger() =>
            reader.ValueSpan.IndexOfAny((byte)'.', (byte)'e', (byte)'E') < 0;

        private readonly void ExpectInteger()
        {
            if (Token != JsonTokenType.Number || !IsInteger())
            {
                throw new NotAnExportException("Not an OTLP export: no integer where one is expected");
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
