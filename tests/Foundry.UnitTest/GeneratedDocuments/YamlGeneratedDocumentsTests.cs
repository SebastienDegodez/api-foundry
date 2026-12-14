using Foundry.Domain.Design;
using Foundry.Infrastructure.GeneratedDocuments;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace Foundry.UnitTest.GeneratedDocuments;

/// <summary>
/// The YAML writer of generated documents, beyond what contract-from-traffic.feature reads: the order and the forms of each
/// node, and a text that a YAML reader would take for a number, a boolean or null staying a text.
/// </summary>
public sealed class YamlGeneratedDocumentsTests
{


    [Fact]
    public async Task The_async_writer_writes_the_document_the_sync_writer_writes()
    {
        const string text = "openapi: 3.0.3";
        var document = Mapping((text, new DocumentText(text)));

        var written = await writer.WriteAsync(document, TestContext.Current.CancellationToken);

        Assert.Equal(writer.Write(document), written);
    }

    private readonly YamlGeneratedDocuments writer = new();

    [Fact]
    public void WritesEachNodeInItsOrder()
    {
        var document = Mapping(
            ("openapi", new DocumentText("3.1.0")),
            ("paths", Mapping(("/orders/{orderId}", Mapping(
                ("required", new DocumentFlag(true)),
                ("count", new DocumentNumber(38)),
                ("type", new DocumentSequence([new DocumentText("string"), new DocumentText("null")])))))));

        Assert.Equal(
            """
            openapi: 3.1.0
            paths:
              "/orders/{orderId}":
                required: true
                count: 38
                type:
                - string
                - "null"

            """.ReplaceLineEndings("\n"),
            writer.Write(document));
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("NULL")]
    [InlineData("~")]
    [InlineData("on")]
    [InlineData("No")]
    [InlineData("y")]
    [InlineData("201")]
    [InlineData("-1")]
    [InlineData("+1")]
    [InlineData(".inf")]
    [InlineData("1e9")]
    [InlineData("<<")]
    [InlineData("=")]
    [InlineData("2024-01-01")]
    [InlineData("1_000")]
    [InlineData("0x1F")]
    [InlineData("1.2")]
    [InlineData("!!str")]
    [InlineData("{a}")]
    [InlineData("a,b")]
    [InlineData("\tname")]
    [InlineData("a\u0085b")]
    [InlineData("a\u2028b")]
    public void QuotesATextThatWouldReadAsAnotherType(string text)
    {
        var read = Read(writer.Write(Mapping((text, new DocumentText(text)))));

        var (key, value) = Assert.Single(read.Children);
        Assert.All([(YamlScalarNode)key, (YamlScalarNode)value], scalar =>
        {
            Assert.Equal(text, scalar.Value);
            Assert.Equal(ScalarStyle.DoubleQuoted, scalar.Style);
        });
    }

    [Theory]
    [InlineData("a: b")]
    [InlineData("#comment")]
    [InlineData("- item")]
    [InlineData("[x]")]
    [InlineData("line\nbreak")]
    [InlineData("\"quoted\"")]
    [InlineData("Consolidated by Foundry (schema.inference v1, path.naming v2).")]
    public void ATextReadsBackAsItself(string text)
    {
        var read = Read(writer.Write(Mapping((text, new DocumentText(text)))));

        var (key, value) = Assert.Single(read.Children);
        Assert.Equal((text, text), (((YamlScalarNode)key).Value, ((YamlScalarNode)value).Value));
    }

    private static DocumentMapping Mapping(params (string Key, IDocumentNode Value)[] entries)
    {
        var map = new OrderedDictionary<string, IDocumentNode>(StringComparer.Ordinal);
        foreach (var (key, value) in entries)
        {
            map[key] = value;
        }
        return new DocumentMapping(map);
    }

    private static YamlMappingNode Read(string yaml)
    {
        var stream = new YamlStream();
        stream.Load(new StringReader(yaml));
        return (YamlMappingNode)stream.Documents[0].RootNode;
    }
}
