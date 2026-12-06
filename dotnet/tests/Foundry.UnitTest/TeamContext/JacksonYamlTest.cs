using System.Text;
using Foundry.Infrastructure.Shared.Yaml;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// What Java's <c>ObjectMapper(YAMLFactory).readTree</c> (jackson-dataformat-yaml 2.21, SnakeYAML 2.6) gave for the keys
/// the traffic settings read, pinned from a differential run of the Java reads against <see cref="JacksonYaml"/> (see
/// <c>docs/migration/lessons/m3-traffic.md</c>). Each row reads <c>traffic.enabled</c>, <c>traffic.retentionDays</c> and
/// <c>traffic.bodyAliases.request</c> as <c>FileSystemTeamFolder</c> does.
/// </summary>
public sealed class JacksonYamlTest
{
    [Theory]
    [InlineData("false", "OFF")]
    [InlineData("False", "OFF")]
    [InlineData("no", "OFF")]
    [InlineData("OFF", "OFF")]
    [InlineData("fAlse", "ON")]
    [InlineData("n", "ON")]
    [InlineData("\"false\"", "ON")]
    [InlineData("! \"false\"", "OFF")]
    [InlineData("!!bool fAlSe", "OFF")]
    [InlineData("!!bool n", "OFF")]
    [InlineData("!!str false", "ON")]
    [InlineData("&a false", "OFF")]
    [InlineData("!custom false", "ON")]
    [InlineData("!<tag:yaml.org,2002:bool> false", "OFF")]
    [InlineData("0", "ON")]
    public void A_plain_yaml_1_1_false_switches_the_reception_off(string written, string reception)
    {
        var enabled = Traffic($"traffic:\n  enabled: {written}\n").Path("enabled");

        Assert.Equal(reception, enabled.IsBoolean && !enabled.BooleanValue ? "OFF" : "ON");
    }

    [Theory]
    [InlineData("3", 3L)]
    [InlineData("010", 8L)]
    [InlineData("0x1E", 30L)]
    [InlineData("0X1E", null)]
    [InlineData("0b11", 3L)]
    [InlineData("1_0", 10L)]
    [InlineData("+3", 3L)]
    [InlineData("0_3", 3L)]
    [InlineData("08", null)]
    [InlineData("3.0", null)]
    [InlineData("1:30", null)]
    [InlineData("'3'", null)]
    [InlineData("!!int '3'", 3L)]
    [InlineData("!!int 0x10", 16L)]
    [InlineData("!!int abc", null)]
    [InlineData("! 3", 3L)]
    [InlineData("9223372036854775807", 9223372036854775807L)]
    [InlineData("9223372036854775808", null)]
    [InlineData("0xffffffffffffffff", null)]
    [InlineData("2001-12-14", null)]
    public void A_retention_is_a_whole_number_as_yaml_1_1_writes_it(string written, long? days)
    {
        var retention = Traffic($"traffic:\n  retentionDays: {written}\n").Path("retentionDays");

        Assert.Equal(days, retention.IsIntegralNumber && retention.CanConvertToLong ? retention.AsLong : null);
    }

    [Theory]
    [InlineData("[a, 1, true, null, ~, '', 1.5, [x], {k: v}, !!binary aGk=, 2001-12-14, <<, '42']", "a,,2001-12-14,<<,42")]
    [InlineData("{k: a, l: b}", "a,b")]
    [InlineData("a", "")]
    [InlineData("[*x]", "x")]
    [InlineData("[&y a, *y]", "a,y")]
    [InlineData("[yes, no, on, off, y, n, Null, NULL, nUll]", "y,n,nUll")]
    [InlineData("[!!str 1, !custom c, !!int 4, !!bool yes, !!null x, !!float 2]", "1,c")]
    public void Body_aliases_are_the_texts_among_the_items_an_alias_reads_as_its_anchors_name(string written, string texts)
    {
        var request = Traffic($"x: &x anchor\ntraffic:\n  bodyAliases:\n    request: {written}\n").Path("bodyAliases").Path("request");

        Assert.Equal(texts, string.Join(',', request.Elements.Where(item => item.IsTextual).Select(item => item.TextValue)));
    }

    [Theory]
    [InlineData("traffic:\n  enabled: false\ntraffic:\n  retentionDays: 3\n", "ON")]
    [InlineData("traffic:\n  retentionDays: 3\ntraffic:\n  enabled: false\n", "OFF")]
    [InlineData("traffic:\n  enabled: false\n---\n[[[\n", "OFF")]
    [InlineData("---\n---\ntraffic:\n  enabled: false\n", "ON")]
    [InlineData("traffic:\n  enabled: false\n...\n{{{\n", "OFF")]
    [InlineData("﻿traffic:\n  enabled: false\n", "OFF")]
    [InlineData("traffic:\n  enabled: *nope\n", "ON")]
    [InlineData("? traffic\n: enabled: false\n", "OFF")]
    [InlineData("", "ON")]
    [InlineData("- traffic\n", "ON")]
    public void The_first_document_is_read_and_a_key_written_twice_keeps_its_last_value(string written, string reception)
    {
        var enabled = Traffic(written).Path("enabled");

        Assert.Equal(reception, enabled.IsBoolean && !enabled.BooleanValue ? "OFF" : "ON");
    }

    [Theory]
    [InlineData("a: &k traffic\n*k : {enabled: false}\n")]
    [InlineData("? [a]\n: b\n")]
    [InlineData("x: !!int 09\n")]
    [InlineData("x: !!int 0_\n")]
    [InlineData("x: !!int +\n")]
    [InlineData("x: .inf\n")]
    [InlineData("x: !!float abc\n")]
    [InlineData("x: !!binary '%%%'\n")]
    [InlineData("x: !!binary \"aGk\"\n")]
    [InlineData("x: !! 3\n")]
    [InlineData("traffic:\n\tenabled: false\n")]
    public void What_jackson_refuses_is_refused(string written) =>
        Assert.Throws<IOException>(() => JacksonYaml.ReadTree(Encoding.UTF8.GetBytes(written)));

    [Fact]
    public void Numbers_of_more_than_a_thousand_characters_and_more_than_a_thousand_nested_collections_are_refused()
    {
        Assert.Throws<IOException>(() => Read("x: " + new string('1', 1001) + "\n"));
        Assert.Equal(JacksonNodeKind.Object, Read("x: " + new string('1', 999) + "\n").Kind);
        Assert.Equal(JacksonNodeKind.Object, Read("x: " + new string('[', 999) + new string(']', 999) + "\n").Kind);
        Assert.Throws<IOException>(() => Read("x: " + new string('[', 1000) + new string(']', 1000) + "\n"));
    }

    [Fact]
    public void A_document_is_refused_past_three_mebi_code_points_but_not_for_a_comment_after_its_last_token()
    {
        const int limit = 3 * 1024 * 1024;

        Assert.Throws<IOException>(() => Read("traffic:\n  enabled: false\nx: '" + new string('a', limit + 10) + "'\n"));
        Assert.Equal(JacksonNodeKind.Object, Read("traffic:\n  enabled: false\nx: '" + new string('a', limit - 40) + "'\n").Kind);
        Assert.Equal(JacksonNodeKind.Object, Read("traffic:\n  enabled: false\n# " + new string('a', limit + 10) + "\n").Kind);
    }

    [Theory]
    [InlineData(new byte[] { 0xC3, 0x28 }, false)]
    [InlineData(new byte[] { 0xC1, 0x81 }, true)]
    [InlineData(new byte[] { 0xC0, 0x80 }, false)]
    [InlineData(new byte[] { 0xED, 0xA0, 0x80 }, false)]
    [InlineData(new byte[] { 0xED, 0xA0, 0xBD, 0xED, 0xB8, 0x80 }, true)]
    [InlineData(new byte[] { 0xF4, 0x90, 0x80, 0x80 }, false)]
    [InlineData(new byte[] { 0xE2, 0x82 }, false)]
    [InlineData(new byte[] { 0x01 }, false)]
    [InlineData(new byte[] { 0xEF, 0xBF, 0xBE }, false)]
    public void Bytes_are_decoded_as_jacksons_lenient_utf8_reader_and_read_when_snakeyaml_finds_them_printable(byte[] value, bool read)
    {
        byte[] content = [.. "traffic:\n  enabled: false\nx: "u8, .. value, (byte)'\n'];

        if (read)
        {
            Assert.Equal(JacksonNodeKind.Object, JacksonYaml.ReadTree(content).Kind);
        }
        else
        {
            Assert.Throws<IOException>(() => JacksonYaml.ReadTree(content));
        }
    }

    [Fact]
    public void A_character_far_after_the_first_document_is_never_read()
    {
        byte[] content = [.. Encoding.UTF8.GetBytes("traffic:\n  enabled: false\n---\nx: " + new string('a', 5000)), 0x01, (byte)'\n'];

        Assert.Equal(JacksonNodeKind.Object, JacksonYaml.ReadTree(content).Kind);
    }

    /// <summary>
    /// Java reads a stream by chunks and stops after the first document; past the code point limit, only blanks and
    /// comments can be read up to the next token, which a further token refuses. The rows were printed by Java (13 MiB of
    /// filler, past the prefix <see cref="JacksonYaml.PrefixBytes"/> read before parsing).
    /// </summary>
    [Theory]
    [InlineData("traffic:\n", "#", "\n  enabled: false\n", "refused")]
    [InlineData("traffic:\n  enabled: false\n", "#", "\n", "false")]
    [InlineData("traffic:\n  enabled: false\n# ", "\u00e9", "\n", "false")]
    [InlineData("traffic:\n  enabled: false\n", "#", "\n---\nx: 1\n", "false")]
    [InlineData("traffic:\n  enabled: false\n", "#", "\n\u0001", "refused")]
    [InlineData("", "#", "\ntraffic:\n  enabled: false\n", "refused")]
    [InlineData("", "#", "\n", "missing")]
    public void A_stream_is_read_past_its_bounded_prefix_only_through_blanks_and_comments(string head, string filler, string tail, string read)
    {
        var bytes = Encoding.UTF8.GetBytes(head + string.Concat(Enumerable.Repeat(filler, (13 * 1024 * 1024) / Encoding.UTF8.GetByteCount(filler))) + tail);
        using var stream = new MemoryStream(bytes);

        if (read == "refused")
        {
            Assert.Throws<IOException>(() => JacksonYaml.ReadTree(stream));
        }
        else
        {
            var root = JacksonYaml.ReadTree(stream);
            Assert.Equal(read, root.Kind == JacksonNodeKind.Missing ? "missing" : root.Path("traffic").Path("enabled").BooleanValue.ToString().ToLowerInvariant());
        }
    }

    private static JacksonNode Read(string text) => JacksonYaml.ReadTree(Encoding.UTF8.GetBytes(text));

    private static JacksonNode Traffic(string text) => Read(text).Path("traffic");
    [Fact]
    public void Reading_a_stream_reads_a_bounded_prefix_past_the_first_document()
    {
        var garbage = Encoding.UTF8.GetBytes(string.Concat(Enumerable.Repeat("]: [ {\n", 32 * 1024 * 1024 / 7)));
        using var stream = new CountingStream(new MemoryStream([.. "traffic:\n  enabled: false\n---\n"u8, .. garbage]));

        var enabled = JacksonYaml.ReadTree(stream).Path("traffic").Path("enabled");

        Assert.False(enabled.BooleanValue);
        Assert.InRange(stream.BytesRead, 1, JacksonYaml.PrefixBytes + (4L * JacksonYaml.ReadChunk));
    }

    /// <summary>Counts what the reader takes, a clock-free proof that the bytes after the first document stay unread.</summary>
    private sealed class CountingStream(Stream inner) : Stream
    {
        public long BytesRead { get; private set; }

        public override bool CanRead => true;
        public override bool CanSeek => inner.CanSeek;
        public override bool CanWrite => false;
        public override long Length => inner.Length;
        public override long Position { get => inner.Position; set => inner.Position = value; }

        public override int Read(byte[] buffer, int offset, int count) => Count(inner.Read(buffer, offset, count));

        public override int Read(Span<byte> buffer) => Count(inner.Read(buffer));

        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => inner.Seek(offset, origin);
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        protected override void Dispose(bool disposing)
        {
            if (disposing) { inner.Dispose(); }
            base.Dispose(disposing);
        }

        private int Count(int read)
        {
            BytesRead += read;
            return read;
        }
    }
}
