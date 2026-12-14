using System.Text;
using Foundry.Infrastructure.TeamContext;
using YamlDotNet.RepresentationModel;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// How a team's YAML file is read (<see cref="TeamYaml"/>): YAML 1.2 core schema scalars, the first document only, and
/// the bounds that keep an untrusted file from exhausting the server.
/// </summary>
public sealed class TeamYamlTest
{
    [Theory]
    [InlineData("false", false)]
    [InlineData("FALSE", false)]
    [InlineData("true", true)]
    [InlineData("False", false)]
    [InlineData("TRUE", true)]
    [InlineData("!!bool false", false)]
    [InlineData("\"false\"", null)]
    [InlineData("!!str false", null)]
    [InlineData("no", null)]
    [InlineData("0", null)]
    public void A_boolean_is_a_core_schema_boolean(string written, bool? value) =>
        Assert.Equal(value, Traffic($"traffic:\n  enabled: {written}\n").Field("enabled").Boolean());

    [Theory]
    [InlineData("3", 3L)]
    [InlineData("+3", 3L)]
    [InlineData("0x1E", 30L)]
    [InlineData("0o10", 8L)]
    [InlineData("!!int '3'", 3L)]
    [InlineData("'3'", null)]
    [InlineData("3.0", null)]
    [InlineData("soon", null)]
    [InlineData("9223372036854775807", long.MaxValue)]
    [InlineData("9223372036854775808", null)]
    [InlineData("0xffffffffffffffff", null)]
    [InlineData("0x", null)]
    [InlineData("0o", null)]
    [InlineData("0x1G", null)]
    [InlineData("0o19", null)]
    public void A_whole_number_is_a_core_schema_integer_within_a_long(string written, long? days) =>
        Assert.Equal(days, Traffic($"traffic:\n  retentionDays: {written}\n").Field("retentionDays").Integer());

    [Theory]
    [InlineData("[a, 1, true, null, ~, '', 1.5, [x], {k: v}, '42', !!str 7]", "a,,42,7")]
    [InlineData("{k: a, l: b}", "a,b")]
    [InlineData("a", "")]
    [InlineData("[! 7, Null, NULL, '', Infinity, NaN, 1., 1e5, !local x]", "7,,Infinity,NaN,x")]
    [InlineData("[.inf, .Inf, .INF, +.inf, -.inf, -.INF, .nan, .NaN, .NAN, '.inf']", ".inf")]
    public void The_texts_are_the_string_scalars_among_the_items(string written, string texts)
    {
        var request = Traffic($"traffic:\n  bodyAliases:\n    request: {written}\n").Field("bodyAliases").Field("request");

        Assert.Equal(texts, string.Join(',', request.Elements().Where(item => item.IsText()).Select(item => ((YamlScalarNode)item).Value)));
    }

    [Theory]
    [InlineData("null", null, true)]
    [InlineData("!!null x", null, true)]
    [InlineData("!!str null", "null", false)]
    [InlineData("'~'", "~", false)]
    [InlineData(".inf", ".inf", false)]
    public void A_null_has_no_text(string written, string? text, bool isNull)
    {
        var value = Traffic($"traffic:\n  value: {written}\n").Field("value");

        Assert.Equal(text, value.ScalarText());
        Assert.Equal(isNull, value.IsNull());
    }

    [Theory]
    [InlineData("traffic:\n  enabled: false\n---\n[[[\n", false)]
    [InlineData("traffic:\n  enabled: false\n...\n{{{\n", false)]
    [InlineData("---\n---\ntraffic:\n  enabled: false\n", null)]
    [InlineData("", null)]
    [InlineData("- traffic\n", null)]
    public void Only_the_first_document_is_read(string written, bool? enabled) =>
        Assert.Equal(enabled, Traffic(written).Field("enabled").Boolean());

    [Theory]
    [InlineData("traffic:\n\tenabled: false\n")]
    [InlineData("traffic:\n  enabled: *nope\n")]
    [InlineData("{{{ x")]
    [InlineData("traffic:\n  bodyAliases:\n    request: [&y a, *y]\n")]
    [InlineData("? &a [*a]\n: v\n")]
    [InlineData("? [a]\n: v\n")]
    [InlineData("&k traffic: x\n*k : y\n")]
    public void What_is_not_yaml_is_refused(string written) => Assert.Throws<IOException>(() => Read(written));

    [Fact]
    public void Deeply_nested_collections_are_refused()
    {
        Assert.NotNull(Read("x: " + new string('[', TeamYaml.MostNesting - 1) + new string(']', TeamYaml.MostNesting - 1) + "\n"));
        Assert.Throws<IOException>(() => Read("x: " + new string('[', 100_000) + new string(']', 100_000) + "\n"));
    }

    [Fact]
    public void Sibling_collections_do_not_add_up_to_the_nesting_bound() =>
        Assert.NotNull(Read("x: [" + string.Join(", ", Enumerable.Repeat("[]", TeamYaml.MostNesting + 6)) + "]\n"));

    [Fact]
    public void A_folder_is_refused_as_an_input_output_error()
    {
        var folder = Directory.CreateTempSubdirectory("team-yaml-").FullName;
        try
        {
            Assert.Throws<IOException>(() => TeamYaml.ReadFirstDocument(folder));
        }
        finally
        {
            Directory.Delete(folder);
        }
    }

    [Fact]
    public void A_first_document_longer_than_the_bound_is_refused()
    {
        Assert.Throws<IOException>(() => Read("traffic:\n  enabled: false\nx: '" + new string('a', TeamYaml.MostCharacters) + "'\n"));
        Assert.NotNull(Read("traffic:\n  enabled: false\nx: '" + new string('a', TeamYaml.MostCharacters / 2) + "'\n"));
    }

    [Fact]
    public void Utf8_bytes_are_read_with_or_without_a_byte_order_mark_and_others_are_refused()
    {
        var file = Path.GetTempFileName();
        try
        {
            File.WriteAllBytes(file, [.. "traffic:\n  enabled: false\nx: "u8, 0xC3, 0x28, (byte)'\n']);

            Assert.Throws<IOException>(() => TeamYaml.ReadFirstDocument(file));

            File.WriteAllBytes(file, [0xEF, 0xBB, 0xBF, .. "traffic:\n  enabled: false\n"u8]);
            Assert.False(TeamYaml.ReadFirstDocument(file).Field("traffic").Field("enabled").Boolean());
        }
        finally
        {
            File.Delete(file);
        }
    }

    [Fact]
    public async Task The_async_read_gives_the_root_and_refuses_a_missing_file_an_oversize_one_and_bytes_that_are_not_utf8()
    {
        var cancellation = TestContext.Current.CancellationToken;
        var file = Path.GetTempFileName();
        try
        {
            File.WriteAllText(file, "traffic:\n  enabled: false\n");
            Assert.False((await TeamYaml.ReadFirstDocumentAsync(file, cancellation)).Field("traffic").Field("enabled").Boolean());

            File.WriteAllText(file, "x: '" + new string('a', TeamYaml.MostCharacters) + "'\n");
            await Assert.ThrowsAsync<IOException>(() => TeamYaml.ReadFirstDocumentAsync(file, cancellation));

            File.WriteAllBytes(file, [.. "x: "u8, 0xC3, 0x28, (byte)'\n']);
            await Assert.ThrowsAsync<IOException>(() => TeamYaml.ReadFirstDocumentAsync(file, cancellation));
        }
        finally
        {
            File.Delete(file);
        }

        await Assert.ThrowsAsync<FileNotFoundException>(() => TeamYaml.ReadFirstDocumentAsync(file, cancellation));
    }

    private static YamlNode? Read(string text) => TeamYaml.ReadFirstDocument(new StringReader(text));

    private static YamlNode? Traffic(string text) => Read(text).Field("traffic");
}
