using System.Net;
using System.Net.Sockets;
using System.Text;
using Foundry.Application.Shared.Design;
using Foundry.Infrastructure.OpenApi;

namespace Foundry.UnitTest.DesignAdapters;

/// <summary>
/// A contract is hostile input (§11 Isolation): a reference to a URL or to a file of the server is never followed. A local
/// server counts the connections it receives while the hostile contracts of the Java tests are read: it must receive none.
/// </summary>
public sealed class OpenApiContractReaderHostileTests : IDisposable
{
    private readonly OpenApiContractReader reader = new();
    private readonly TcpListener server = new(IPAddress.Loopback, 0);
    private readonly string directory = Directory.CreateTempSubdirectory("foundry-hostile").FullName;
    private int connections;

    public OpenApiContractReaderHostileTests()
    {
        server.Start();
        _ = Accept();
    }

    public static TheoryData<string> Probes() =>
    [
        "A", "C", "CB-default", "CB-example", "CB-x-cb", "CB-comp", "D", "DISC", "E", "EXV", "F", "G", "H", "I",
        "B-comp", "B-hdr", "B-links", "B-misc", "B-propnames", "B-tag", "B-uni.json", "P1", "P1f", "P1u", "P1r", "P2", "P3",
    ];

    [Theory]
    [MemberData(nameof(Probes))]
    public async Task EveryHostileContractIsRefusedAndTheServerIsNeverReached(string probe)
    {
        var contract = Contracts.Inline(Probe(probe));

        Assert.Throws<ContractNotSupportedException>(() => reader.Read(contract));
        await Task.Delay(50, TestContext.Current.CancellationToken);
        Assert.Equal(0, Volatile.Read(ref connections));
    }

    [Theory]
    [InlineData("$secret")]
    [InlineData("file://$secret")]
    [InlineData("local.json")]
    [InlineData("../local.json#/x")]
    [InlineData("http://127.0.0.1:9/remote.json")]
    [InlineData("//evil.example/x.json")]
    public void ARemoteOrFileReferenceIsRefused(string reference)
    {
        var secret = Path.Combine(directory, "local.json");
        File.WriteAllText(secret, "{\"type\": \"string\"}");

        Assert.Throws<ContractNotSupportedException>(() => reader.Read(Contracts.Inline(WithReference(reference.Replace("$secret", secret, StringComparison.Ordinal)))));
    }

    [Theory]
    [InlineData("'#/components/schemas/X'")]
    [InlineData("X")]
    public void ADiscriminatorMapsInsideTheDocumentByPointerOrByName(string mapping)
    {
        Assert.NotEmpty(reader.Read(Contracts.Inline(Discriminated(mapping))).OperationKeys());
    }

    [Theory]
    [InlineData("'../x.json'")]
    [InlineData("'x.yaml'")]
    [InlineData("'http://127.0.0.1:9/x'")]
    [InlineData("'/etc/x'")]
    public void ADiscriminatorThatMapsOutsideTheDocumentIsRefused(string mapping)
    {
        Assert.Throws<ContractNotSupportedException>(() => reader.Read(Contracts.Inline(Discriminated(mapping))));
    }

    [Theory]
    [InlineData("default")]
    [InlineData("example")]
    [InlineData("examples")]
    [InlineData("x-cb")]
    [InlineData("value")]
    public void UnderCallbacksNothingIsExampleData(string expression)
    {
        var contract = """
            openapi: 3.0.3
            info: {title: t, version: '1'}
            paths:
              /a:
                get:
                  responses: {'200': {description: ok}}
                  callbacks:
                    cb:
                      EXPRESSION:
                        post: {requestBody: {content: {application/json: {schema: {$ref: '../c.json'}}}}, responses: {'200': {description: ok}}}
            """.Replace("EXPRESSION", expression, StringComparison.Ordinal);

        Assert.Throws<ContractNotSupportedException>(() => reader.Read(Contracts.Inline(contract)));
    }

    [Theory]
    [InlineData("properties: {example: {$ref: '../a.json'}}")]
    [InlineData("properties: {x-link: {$ref: '../a.json'}}")]
    [InlineData("properties: {default: {$ref: '../a.json'}}")]
    public void ASchemaNamedLikeExampleDataIsStillRead(string named)
    {
        var contract = $"openapi: 3.0.3\ninfo: {{title: t, version: '1'}}\npaths:\n  /a:\n    get:\n      responses:\n        '200':\n          description: ok\n          content:\n            application/json:\n              schema: {{type: object, {named}}}\n";

        Assert.Throws<ContractNotSupportedException>(() => reader.Read(Contracts.Inline(contract)));
    }

    [Fact]
    public void AnExtensionThatLeavesTheDocumentIsRefused()
    {
        var contract = "openapi: 3.0.3\ninfo: {title: t, version: '1', x-e: {$ref: '../e.json'}}\npaths:\n  /a:\n    get:\n      responses: {'200': {description: ok}}\n";

        Assert.Throws<ContractNotSupportedException>(() => reader.Read(Contracts.Inline(contract)));
    }

    [Fact]
    public void ATextOverTheSizeLimitIsRefused()
    {
        var padding = new string('x', 3 * 1024 * 1024);

        Assert.Throws<ContractNotSupportedException>(() => reader.Read(Contracts.Inline("openapi: 3.0.3\ninfo: {title: t, version: '1'}\nx: " + padding + "\npaths: {}\n")));
    }

    [Theory]
    [InlineData(1_000)]
    [InlineData(100_000)]
    public void ATextNestedTooDeepIsRefusedWithoutOverflowingTheStack(int depth)
    {
        var nested = new string('[', depth) + new string(']', depth);

        Assert.Throws<ContractNotSupportedException>(() => reader.Read(Contracts.Inline("openapi: 3.0.3\ninfo: {title: t, version: '1'}\nx: " + nested + "\npaths: {}\n")));
    }

    [Fact]
    public void AnAliasThatExpandsToAHugeDocumentIsRefused()
    {
        var text = new StringBuilder("openapi: 3.0.3\ninfo: {title: t, version: '1'}\nx0: &a0 [lol, lol, lol, lol, lol, lol, lol, lol, lol]\n");
        for (var level = 1; level < 9; level++)
        {
            text.Append(System.Globalization.CultureInfo.InvariantCulture, $"x{level}: &a{level} [{string.Join(", ", Enumerable.Repeat($"*a{level - 1}", 9))}]\n");
        }

        text.Append("paths: {}\n");

        Assert.Throws<ContractNotSupportedException>(() => reader.Read(Contracts.Inline(text.ToString())));
    }

    [Fact]
    public void AFanOutOfReferencesIsRefusedBeforeItExhaustsTheMemory()
    {
        var text = new StringBuilder("openapi: 3.0.3\ninfo: {title: t, version: '1'}\npaths:\n  /a:\n    get:\n      responses:\n        '200':\n          description: ok\n          content:\n            application/json:\n              schema: {$ref: '#/components/schemas/S0'}\ncomponents:\n  schemas:\n");
        for (var level = 0; level < 30; level++)
        {
            var next = $"{{$ref: '#/components/schemas/S{level + 1}'}}";
            text.Append(System.Globalization.CultureInfo.InvariantCulture, $"    S{level}: {{type: object, properties: {{a: {next}, b: {next}}}}}\n");
        }

        text.Append("    S30: {type: string}\n");

        Assert.Throws<ContractNotSupportedException>(() => reader.Read(Contracts.Inline(text.ToString())));
    }

    public void Dispose()
    {
        server.Stop();
        Directory.Delete(directory, true);
    }

    private async Task Accept()
    {
        try
        {
            while (true)
            {
                using var client = await server.AcceptTcpClientAsync();
                Interlocked.Increment(ref connections);
            }
        }
        catch (Exception stopped) when (stopped is ObjectDisposedException or SocketException or InvalidOperationException)
        {
            // The server is stopped: nothing more to count.
        }
    }

    private string Probe(string name) =>
        Contracts.Text($"openapi/hostile/{(name.Contains('.', StringComparison.Ordinal) ? name : name + ".yaml")}")
            .Replace("${server}", "http://127.0.0.1:" + ((IPEndPoint)server.LocalEndpoint).Port, StringComparison.Ordinal)
            .Replace("${file}", Path.Combine(directory, "local.json"), StringComparison.Ordinal);

    private static string WithReference(string reference) =>
        $"openapi: 3.0.3\ninfo: {{title: t, version: '1'}}\npaths:\n  /x:\n    get:\n      responses:\n        '200':\n          description: ok\n          content:\n            application/json:\n              schema: {{$ref: '{reference}'}}\n";

    private static string Discriminated(string mapping) =>
        $"openapi: 3.0.3\ninfo: {{title: t, version: '1'}}\npaths:\n  /a:\n    get:\n      responses:\n        '200':\n          description: ok\n          content:\n            application/json:\n              schema:\n                oneOf: [{{$ref: '#/components/schemas/X'}}]\n                discriminator: {{propertyName: k, mapping: {{d: {mapping}}}}}\ncomponents: {{schemas: {{X: {{type: object}}}}}}\n";
}
