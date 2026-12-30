using System.Buffers.Binary;
using System.Globalization;
using System.Text;
using Foundry.Application.Traffic;
using Foundry.Domain.Traffic;

namespace Foundry.Infrastructure.Traffic;

/// <summary>
/// Reads an OTLP trace export in its protobuf encoding, <c>ExportTraceServiceRequest</c> of the OpenTelemetry protocol
/// (E2.1), whose field numbers are those of its <c>.proto</c> files (<c>Traffic/Protos</c>). Anti-Corruption Layer: each
/// span leaves as its kind and its attributes written as text; an array of scalars is joined with <c>", "</c> (the HTTP
/// header attributes), any other nested value and the protocol's own identifiers are left out, but the span's
/// <c>trace_id</c> of 16 bytes and its <c>span_id</c> and <c>parent_span_id</c> of 8, kept as the hexadecimal attributes
/// of those names in place of a sender's own attributes of those names (E2.9, FR-303). The <c>service.name</c> and the <c>service.version</c> of a resource are given to each of its spans that does not carry its own
/// (E2.4); the resource's other attributes are counted and left out. Walks the bytes field by field (the protobuf wire
/// format), never building the export, a span nor an attribute as protocol objects, and skips
/// what it leaves out without reading it. Their number is bounded by the bytes read (§11 Innocuité): at most
/// <see cref="Least"/> plus one span per <see cref="BytesPerSpan"/> bytes and one attribute or array element per
/// <see cref="BytesPerAttribute"/> bytes, which any real export stays well within (a Collector's batch of 8 192 spans of
/// 15 attributes among them); beyond, <see cref="TracesTooLargeException"/>. Refuses a payload that is not such an
/// export with <see cref="TracesNotReadableException"/>. The caller bounds the payload.
/// </summary>
internal static class OtlpProtobufTraces
{
    internal const int Least = 4_096;
    internal const int BytesPerSpan = 48;
    internal const int BytesPerAttribute = 24;
    private const string Joined = ", ";
    private const int Varint = 0;
    private const int Fixed64 = 1;
    private const int LengthDelimited = 2;
    private const int StartGroup = 3;
    private const int EndGroup = 4;
    private const int Fixed32 = 5;
    private static readonly uint ResourceSpans = Tag(1, LengthDelimited);
    private static readonly uint Resource = Tag(1, LengthDelimited);
    private static readonly uint ResourceAttribute = Tag(1, LengthDelimited);
    private static readonly uint ScopeSpans = Tag(2, LengthDelimited);
    private static readonly uint SpanField = Tag(2, LengthDelimited);
    private const int TraceIdBytes = 16;
    private const int SpanIdBytes = 8;
    private static readonly uint KindField = Tag(6, Varint);
    private static readonly uint Attribute = Tag(9, LengthDelimited);
    private static readonly uint Key = Tag(1, LengthDelimited);
    private static readonly uint Value = Tag(2, LengthDelimited);
    private static readonly uint StringValue = Tag(1, LengthDelimited);
    private static readonly uint BoolValue = Tag(2, Varint);
    private static readonly uint IntValue = Tag(3, Varint);
    private static readonly uint DoubleValue = Tag(4, Fixed64);
    private static readonly uint ArrayValue = Tag(5, LengthDelimited);
    private static readonly uint Element = Tag(1, LengthDelimited);
    private static readonly Dictionary<uint, (string Name, int Bytes)> IdentifierFields = new()
    {
        [Tag(1, LengthDelimited)] = (SpanAttributes.Trace, TraceIdBytes),
        [Tag(2, LengthDelimited)] = (SpanAttributes.SpanId, SpanIdBytes),
        [Tag(4, LengthDelimited)] = (SpanAttributes.ParentSpanId, SpanIdBytes),
    };

    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    /// <summary>The spans of the protobuf export these bytes hold.</summary>
    public static IReadOnlyList<Span> Spans(ReadOnlyMemory<byte> payload)
    {
        try
        {
            var read = new Read(payload);
            read.Fields(ResourceSpans, read.ResourceSpans);
            return read.Spans();
        }
        catch (NotAnExportException notAnExport)
        {
            throw new TracesNotReadableException(notAnExport);
        }
        catch (DecoderFallbackException notUtf8)
        {
            throw new TracesNotReadableException(notUtf8);
        }
    }

    /// <summary>The span kind of its number in OTLP; unspecified for any other.</summary>
    internal static SpanKind Kind(int kind) => kind switch
    {
        1 => SpanKind.Internal,
        2 => SpanKind.Server,
        3 => SpanKind.Client,
        4 => SpanKind.Producer,
        5 => SpanKind.Consumer,
        _ => SpanKind.Unspecified,
    };

    /// <summary>The tag of a field on the wire: its number and its wire type.</summary>
    private static uint Tag(int field, int wireType) => (uint)((field << 3) | wireType);

    /// <summary>Bytes that are no protobuf export.</summary>
    private sealed class NotAnExportException(string message) : Exception(message);

    /// <summary>
    /// The export being read: the bytes, the position and the limit of the message being read, and the spans and attributes read so far.
    /// </summary>
    private sealed class Read(ReadOnlyMemory<byte> payload)
    {
        private const int Unlimited = int.MaxValue;
        private readonly List<KeptSpan> spans = [];
        private int position;
        private int limit = Unlimited;
        private long attributes;

        public IReadOnlyList<Span> Spans() => [.. spans.Select(span => span.Span())];

        /// <summary>The spans of one resource, given its service whatever the order of its fields.</summary>
        public void ResourceSpans()
        {
            var first = spans.Count;
            var resource = new Dictionary<string, string>(StringComparer.Ordinal);
            for (var read = Next(); read != 0; read = Next())
            {
                if (read == Resource)
                {
                    Nested(() => Fields(ResourceAttribute, () => AttributeOf(resource)));
                    continue;
                }

                if (read == ScopeSpans)
                {
                    Nested(() => Fields(SpanField, Span));
                    continue;
                }

                SkipField(read);
            }

            KeptSpan.Serve(spans.Skip(first), resource);
        }

        public void Fields(uint tag, Action nested)
        {
            for (var read = Next(); read != 0; read = Next())
            {
                if (read == tag)
                {
                    Nested(nested);
                    continue;
                }

                SkipField(read);
            }
        }

        private void Span()
        {
            if (spans.Count >= Least + (position / BytesPerSpan))
            {
                throw new TracesTooLargeException("spans");
            }

            var kind = 0;
            var identifiers = new Dictionary<string, string>(StringComparer.Ordinal);
            var texts = new Dictionary<string, string>(StringComparer.Ordinal);
            for (var read = Next(); read != 0; read = Next())
            {
                if (read == KindField)
                {
                    kind = (int)ReadVarint32();
                    continue;
                }

                if (IdentifierFields.TryGetValue(read, out var identifier))
                {
                    Identifier(identifiers, identifier.Name, identifier.Bytes);
                    continue;
                }

                if (read == Attribute)
                {
                    Nested(() => AttributeOf(texts));
                    continue;
                }

                SkipField(read);
            }

            spans.Add(new KeptSpan(Kind(kind), KeptSpan.Identified(texts, identifiers)));
        }

        /// <summary>
        /// An identifier of the span as hexadecimal text, its trace id when it holds 16 bytes, its span id or its parent's
        /// when it holds 8 (E2.9, FR-303); any other length is skipped unread and drops the identifier read before it.
        /// </summary>
        private void Identifier(Dictionary<string, string> identifiers, string name, int bytes)
        {
            var length = ReadLength();
            identifiers.Remove(name);
            if (length != bytes)
            {
                SkipBytes(length);
                return;
            }

            identifiers[name] = Convert.ToHexStringLower(ReadBytes(length).Span);
        }

        private void AttributeOf(Dictionary<string, string> texts)
        {
            Counted();
            var key = string.Empty;
            string? text = null;
            for (var read = Next(); read != 0; read = Next())
            {
                if (read == Key)
                {
                    key = ReadString();
                    continue;
                }

                if (read == Value)
                {
                    text = AnyValue(arrays: true);
                    continue;
                }

                SkipField(read);
            }

            if (text is not null)
            {
                texts.TryAdd(key, text);
            }
        }

        /// <summary>The text of an <c>AnyValue</c>; an array's only at the attribute's level.</summary>
        private string? AnyValue(bool arrays)
        {
            var outer = PushLimit(ReadLength());
            string? text = null;
            for (var read = Next(); read != 0; read = Next())
            {
                if (read == ArrayValue && arrays)
                {
                    text = Array();
                    continue;
                }

                var scalar = Scalar(read);
                if (scalar is null)
                {
                    SkipField(read);
                    continue;
                }

                text = scalar;
            }

            limit = outer;
            return text;
        }

        private string? Scalar(uint read)
        {
            if (read == StringValue)
            {
                return ReadString();
            }

            if (read == BoolValue)
            {
                return ReadVarint64() != 0 ? "true" : "false";
            }

            if (read == IntValue)
            {
                return ((long)ReadVarint64()).ToString(CultureInfo.InvariantCulture);
            }

            return read == DoubleValue
                ? BitConverter.Int64BitsToDouble(BinaryPrimitives.ReadInt64LittleEndian(ReadBytes(8).Span)).ToString("R", CultureInfo.InvariantCulture)
                : null;
        }

        /// <summary>The scalar elements of an array joined, each element counted.</summary>
        private string Array()
        {
            var joined = new List<string>();
            var outer = PushLimit(ReadLength());
            for (var read = Next(); read != 0; read = Next())
            {
                if (read == Element)
                {
                    Counted();
                    if (AnyValue(arrays: false) is { } element)
                    {
                        joined.Add(element);
                    }

                    continue;
                }

                SkipField(read);
            }

            limit = outer;
            return string.Join(Joined, joined);
        }

        private void Counted()
        {
            attributes++;
            if (attributes > Least + (position / BytesPerAttribute))
            {
                throw new TracesTooLargeException("attributes");
            }
        }

        private void Nested(Action nested)
        {
            var outer = PushLimit(ReadLength());
            nested();
            limit = outer;
        }

        /// <summary>The next tag, none at the end; OTLP has no group, whose tags are refused.</summary>
        private uint Next()
        {
            if (AtEnd())
            {
                return 0;
            }

            var read = ReadVarint32();
            if (read >> 3 == 0)
            {
                throw new NotAnExportException("Protocol message contained an invalid tag (zero).");
            }

            var wireType = (int)(read & 7);
            if (wireType is StartGroup or EndGroup)
            {
                throw new NotAnExportException("A group in an OTLP export");
            }

            return read;
        }

        private void SkipField(uint tag)
        {
            switch ((int)(tag & 7))
            {
                case Varint:
                    ReadVarint64();
                    return;
                case Fixed64:
                    SkipBytes(8);
                    return;
                case LengthDelimited:
                    SkipBytes(ReadLength());
                    return;
                case Fixed32:
                    SkipBytes(4);
                    return;
                default:
                    throw new NotAnExportException("Protocol message tag had invalid wire type.");
            }
        }

        /// <summary>The end of what can be read now: the limit of the message, or the end of the bytes.</summary>
        private int End => Math.Min(limit, payload.Length);

        private bool AtEnd() => position >= End;

        private int PushLimit(int length)
        {
            var newLimit = (long)position + length;
            if (newLimit > limit)
            {
                throw Truncated();
            }

            var outer = limit;
            limit = (int)newLimit;
            return outer;
        }

        /// <summary>A length, read as a 32-bit varint, refused when negative.</summary>
        private int ReadLength()
        {
            var length = (int)ReadVarint32();
            return length < 0 ? throw new NotAnExportException("CodedInputStream encountered an embedded string or message which claimed to have negative size.") : length;
        }

        private string ReadString()
        {
            var length = ReadLength();
            return length == 0 ? string.Empty : StrictUtf8.GetString(ReadBytes(length).Span);
        }

        private ReadOnlyMemory<byte> ReadBytes(int length)
        {
            if ((long)position + length > End)
            {
                throw Truncated();
            }

            var bytes = payload.Slice(position, length);
            position += length;
            return bytes;
        }

        private void SkipBytes(int length)
        {
            if (length < 0)
            {
                throw new NotAnExportException("CodedInputStream encountered an embedded string or message which claimed to have negative size.");
            }

            ReadBytes(length);
        }

        /// <summary>A varint read as 32 bits: up to ten bytes, the upper ones discarded, as the protobuf encoding says.</summary>
        private uint ReadVarint32() => (uint)ReadVarint64();

        /// <summary>A varint of at most ten bytes; refused when longer or cut.</summary>
        private ulong ReadVarint64()
        {
            ulong value = 0;
            for (var shift = 0; shift < 64; shift += 7)
            {
                if (position >= End)
                {
                    throw Truncated();
                }

                var current = payload.Span[position++];
                value |= (ulong)(current & 0x7F) << shift;
                if ((current & 0x80) == 0)
                {
                    return value;
                }
            }

            throw new NotAnExportException("CodedInputStream encountered a malformed varint.");
        }

        private static NotAnExportException Truncated() =>
            new("While parsing a protocol message, the input ended unexpectedly in the middle of a field.");
    }
}
