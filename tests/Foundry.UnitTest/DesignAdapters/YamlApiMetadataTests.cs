using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ApiMetadata;

namespace Foundry.UnitTest.DesignAdapters;

/// <summary>
/// The APIMetadata adapters of #626: the writer emits the file Microcks imports, rules as a literal block; the folder reader
/// finds the dispatchers the API's APIMetadata files already fix, and nothing in a file of another API, another kind or no YAML.
/// </summary>
public sealed class YamlApiMetadataTests : IDisposable
{
    private static readonly ApiIdentity Quotes = ApiIdentity.Of("Contract Quotes", "1.0");

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-metadata-").FullName;

    [Fact]
    public async Task The_writer_emits_each_dispatcher_with_its_rules_as_a_literal_block()
    {
        var written = await new YamlApiMetadataWriter().WriteAsync(
            Quotes,
            [
                new OperationDispatcher(new OperationKey("GET /contracts/{contractId}"), new MicrocksDispatcher("FALLBACK", "{\"dispatcher\": \"URI_PARTS\"}")),
                new OperationDispatcher(new OperationKey("POST /contracts/quotes"), new MicrocksDispatcher("JS", "if (a) return \"b\";\nreturn \"nominal\";")),
            ],
            TestContext.Current.CancellationToken);

        Assert.Equal(
            """
            apiVersion: mocks.microcks.io/v1alpha1
            kind: APIMetadata
            metadata:
              name: Contract Quotes
              version: "1.0"
            operations:
              GET /contracts/{contractId}:
                dispatcher: FALLBACK
                dispatcherRules: |-
                  {"dispatcher": "URI_PARTS"}
              POST /contracts/quotes:
                dispatcher: JS
                dispatcherRules: |-
                  if (a) return "b";
                  return "nominal";
            ...

            """.Replace("\r\n", "\n", StringComparison.Ordinal),
            written.Replace("\r\n", "\n", StringComparison.Ordinal));
    }

    [Fact]
    public async Task The_folder_reader_finds_the_dispatchers_the_metadata_files_of_the_API_fix()
    {
        Write("overrides.metadata.yaml", Metadata("Contract Quotes", "1.0", "GET /a: {dispatcher: JS, dispatcherRules: 'return \"x\";'}", "GET /b: {delay: 10}"));
        Write("other-api.metadata.yml", Metadata("Other API", "1.0", "GET /c: {dispatcher: JS}"));
        Write("other-version.metadata.yaml", Metadata("Contract Quotes", "2.0", "GET /d: {dispatcher: JS}"));
        Write("examples.yaml", "apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\nmetadata: {name: Contract Quotes, version: \"1.0\"}\noperations:\n  GET /e: {dispatcher: JS}\n");
        Write("broken.yaml", "operations: [unclosed\n");
        Write("notes.txt", Metadata("Contract Quotes", "1.0", "GET /f: {dispatcher: JS}"));

        var read = await new YamlApiMetadataFolder(folder).ReadAsync(Quotes, TestContext.Current.CancellationToken);

        Assert.Equal([new FixedDispatcher(new OperationKey("GET /a"), "overrides.metadata.yaml")], read.FixedDispatchers());
        Assert.True(read.Holds("notes.txt"));
        Assert.True(read.Holds("broken.yaml"));
        Assert.False(read.Holds("contract-quotes-1.0.metadata.yaml"));
    }

    [Fact]
    public async Task A_folder_that_does_not_exist_holds_nothing()
    {
        var read = await new YamlApiMetadataFolder(Path.Combine(folder, "missing")).ReadAsync(Quotes, TestContext.Current.CancellationToken);

        Assert.Empty(read.FixedDispatchers());
        Assert.False(read.Holds("contract-quotes-1.0.metadata.yaml"));
    }

    public void Dispose() => Directory.Delete(folder, recursive: true);

    private static string Metadata(string name, string version, params string[] operations) =>
        "apiVersion: mocks.microcks.io/v1alpha1\nkind: APIMetadata\nmetadata:\n  name: " + name + "\n  version: \"" + version + "\"\noperations:\n"
        + string.Concat(operations.Select(operation => "  " + operation + "\n"));

    private void Write(string name, string text) => File.WriteAllText(Path.Combine(folder, name), text);
}
