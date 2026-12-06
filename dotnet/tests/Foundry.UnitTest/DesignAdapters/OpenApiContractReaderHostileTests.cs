using System.Net;
using System.Net.Sockets;
using System.Text;
using Foundry.Application.Shared.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.OpenApi;

namespace Foundry.UnitTest.DesignAdapters;

/// <summary>The tests that bound the time a hostile contract takes run alone: a bound is meant for the reader, not for the tests that share its CPU.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class HostileContracts
{
    public const string Name = "Hostile contracts, one at a time";
}

/// <summary>
/// A contract is hostile input (§11 Isolation): a reference to a URL or to a file of the server is never followed. A local
/// server counts the connections it receives while the hostile contracts of the Java tests are read: it must receive none.
/// </summary>
[Collection(HostileContracts.Name)]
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
    public void AFanOutOfReferencesThatNeverCycleIsRefusedForItsUnrolledSize()
    {
        var text = new StringBuilder("openapi: 3.0.3\ninfo: {title: t, version: '1'}\npaths:\n  /a:\n    get:\n      responses:\n        '200':\n          description: ok\n          content:\n            application/json:\n              schema: {$ref: '#/components/schemas/S0'}\ncomponents:\n  schemas:\n");
        for (var level = 0; level < 30; level++)
        {
            var next = $"{{$ref: '#/components/schemas/S{level + 1}'}}";
            text.Append(System.Globalization.CultureInfo.InvariantCulture, $"    S{level}: {{type: object, properties: {{a: {next}, b: {next}}}}}\n");
        }

        text.Append("    S30: {type: string}\n");

        Quickly(() => Assert.Throws<ContractNotSupportedException>(() => reader.Read(Contracts.Inline(text.ToString()))));
    }

    [Fact]
    public void AnAllOfThatNamesItselfSeveralTimesIsReadQuicklyWithoutFanningOut()
    {
        var contract = Referencing("S0", "    S0: {allOf: [{$ref: '#/components/schemas/S0'}, {$ref: '#/components/schemas/S0'}, {$ref: '#/components/schemas/S0'}, {type: object, properties: {a: {type: string}}}]}\n");

        var read = Quickly(() => reader.Read(Contracts.Inline(contract)));

        var schema = read.Operation(new OperationKey("GET /a"))!.Specification.Responses.Answering("200")!.Content()!.Body.Schema!;
        Assert.Equal("object", schema.Type.Name);
        Assert.Equal(["a"], schema.Structure.Members.Properties.Names());
    }

    [Fact]
    public void AnAllOfOfSchemasThatEachNameTheNextThreeTimesIsReadOnceEach()
    {
        var schemas = new StringBuilder();
        for (var level = 0; level < 40; level++)
        {
            var next = $"{{$ref: '#/components/schemas/S{level + 1}'}}";
            schemas.Append(System.Globalization.CultureInfo.InvariantCulture, $"    S{level}: {{allOf: [{next}, {next}, {next}]}}\n");
        }

        schemas.Append("    S40: {type: string}\n");

        var read = Quickly(() => reader.Read(Contracts.Inline(Referencing("S0", schemas.ToString()))));

        Assert.Equal("string", read.Operation(new OperationKey("GET /a"))!.Specification.Responses.Answering("200")!.Content()!.Body.Schema!.Type.Name);
    }

    [Fact]
    public void AliasesNestedOverTheDepthLimitAreRefusedWithoutOverflowingTheStack()
    {
        var text = new StringBuilder("openapi: 3.0.3\ninfo: {title: t, version: '1'}\nx0: &a0 [lol]\n");
        for (var level = 1; level < 300; level++)
        {
            text.Append(System.Globalization.CultureInfo.InvariantCulture, $"x{level}: &a{level} [*a{level - 1}]\n");
        }

        text.Append("paths: {}\n");

        Quickly(() => Assert.Throws<ContractNotSupportedException>(() => reader.Read(Contracts.Inline(text.ToString()))));
    }

    [Fact]
    public void ALongChainOfReferencesToReferencesIsRefusedQuickly()
    {
        var schemas = new StringBuilder();
        for (var level = 0; level < 20_000; level++)
        {
            schemas.Append(System.Globalization.CultureInfo.InvariantCulture, $"    S{level}: {{$ref: '#/components/schemas/S{level + 1}'}}\n");
        }

        schemas.Append("    S20000: {type: string}\n");

        Quickly(() => Assert.Throws<ContractNotSupportedException>(() => reader.Read(Contracts.Inline(Referencing("S0", schemas.ToString())))));
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void ALongChainOfReferencesWithTaggedKeysIsRefusedQuickly(bool taggedReference, bool taggedName)
    {
        var keyword = taggedReference ? "!!str $ref" : "$ref";
        var schemas = new StringBuilder();
        for (var level = 0; level < 20_000; level++)
        {
            var name = taggedName && level > 0 ? $"!!str S{level}" : $"S{level}";
            schemas.Append(System.Globalization.CultureInfo.InvariantCulture, $"    {name}: {{{keyword}: '#/components/schemas/S{level + 1}'}}\n");
        }

        schemas.Append("    S20000: {type: string}\n");

        Quickly(() => Assert.Throws<ContractNotSupportedException>(() => reader.Read(Contracts.Inline(Referencing("S0", schemas.ToString())))));
    }

    [Fact]
    public void APlainTextOfMoreThanAMillionNodesIsRefused()
    {
        var items = string.Join(",", Enumerable.Repeat("a", 1_100_000));
        var contract = Referencing("S0", "    S0: {type: string}\n") + "x-many: [" + items + "]\n";

        // No wall-clock bound: parsing a million events is what the cap costs, and the shared CI runner is too slow to time it.
        Assert.Throws<ContractNotSupportedException>(() => reader.Read(Contracts.Inline(contract)));
    }

    [Fact]
    public void AShortChainOfReferencesToReferencesIsRead()
    {
        var contract = Referencing("S0", "    S0: {$ref: '#/components/schemas/S1'}\n    S1: {$ref: '#/components/schemas/S2'}\n    S2: {type: string}\n");

        Assert.Equal(["GET /a"], reader.Read(Contracts.Inline(contract)).OperationKeys().Select(key => key.Value));
    }

    [Theory]
    [InlineData("    S0: {$ref: '#/components/schemas/S0'}\n")]
    [InlineData("    S0: {$ref: '#/components/schemas/S1'}\n    S1: {$ref: '#/components/schemas/S0'}\n")]
    public void ACircularReferenceIsRefused(string schemas)
    {
        Quickly(() => Assert.Throws<ContractNotSupportedException>(() => reader.Read(Contracts.Inline(Referencing("S0", schemas)))));
    }

    [Theory]
    [InlineData(1_000)]
    [InlineData(200_000)]
    public void TheServersOfADocumentNestedTooDeepAreNone(int depth)
    {
        var text = "servers: [{url: 'http://a.local'}]\nx: " + new string('[', depth) + new string(']', depth) + "\n";

        Assert.Empty(Quickly(() => new OpenApiServerHosts().HostsOf(Contracts.Inline(text))));
    }

    [Fact]
    public void AChainOf31ReferencesThatEachCarryASiblingIsRefusedQuickly()
    {
        var schemas = new StringBuilder();
        for (var level = 0; level < 20_000; level++)
        {
            schemas.Append(System.Globalization.CultureInfo.InvariantCulture, $"    S{level}: {{$ref: '#/components/schemas/S{level + 1}', description: d}}\n");
        }

        schemas.Append("    S20000: {type: string}\n");

        Quickly(() => Assert.Throws<ContractNotSupportedException>(() => reader.Read(Contracts.Inline(Referencing("S0", schemas.ToString()).Replace("openapi: 3.0.3", "openapi: 3.1.0", StringComparison.Ordinal)))));
    }

    [Fact]
    public void ManyReferencesToTheSameShortChainAreReadQuickly()
    {
        var chain = new StringBuilder();
        for (var level = 0; level < 7; level++)
        {
            chain.Append(System.Globalization.CultureInfo.InvariantCulture, $"    C{level}: {{$ref: '#/components/schemas/C{level + 1}'}}\n");
        }

        chain.Append("    C7: {type: string}\n");
        var properties = string.Join(", ", Enumerable.Range(0, 60_000).Select(index => $"p{index}: {{$ref: '#/components/schemas/C0'}}"));
        var contract = Referencing("S0", $"    S0: {{type: object, properties: {{{properties}}}}}\n" + chain);

        var read = Quickly(() => reader.Read(Contracts.Inline(contract)));

        var schema = read.Operation(new OperationKey("GET /a"))!.Specification.Responses.Answering("200")!.Content()!.Body.Schema!;
        Assert.Equal(60_000, schema.Structure.Members.Properties.Names().Count);
        Assert.Equal("string", schema.Structure.Members.Properties.Schema("p59999")!.Type.Name);
    }

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    public void ADomainModelWhoseSchemasAllNameEachOtherIsRead(int schemas)
    {
        var model = new StringBuilder();
        for (var index = 0; index < schemas; index++)
        {
            model.Append(System.Globalization.CultureInfo.InvariantCulture, $"    S{index}: {{type: object, properties: {{a: {{$ref: '#/components/schemas/S{(index + 1) % schemas}'}}, b: {{$ref: '#/components/schemas/S{(index + 3) % schemas}'}}, c: {{type: string}}}}}}\n");
        }

        var read = Quickly(() => reader.Read(Contracts.Inline(Referencing("S0", model.ToString()))));

        var root = read.Operation(new OperationKey("GET /a"))!.Specification.Responses.Answering("200")!.Content()!.Body.Schema!;
        Assert.Equal(["a", "b", "c"], root.Structure.Members.Properties.Names());
        Assert.Equal(["a", "b", "c"], root.Structure.Members.Properties.Schema("a")!.Structure.Members.Properties.Names());
    }

    [Fact]
    public void ARealisticallyBigContractIsRead()
    {
        var text = new StringBuilder("openapi: 3.0.3\ninfo: {title: t, version: '1'}\npaths:\n");
        for (var path = 0; path < 5000; path++)
        {
            text.Append(System.Globalization.CultureInfo.InvariantCulture, $"  /p{path}: {{get: {{responses: {{'200': {{description: ok, content: {{application/json: {{schema: {{$ref: '#/components/schemas/M{path % 500}'}}}}}}}}}}}}}}\n");
        }

        text.Append("components:\n  schemas:\n");
        for (var schema = 0; schema < 500; schema++)
        {
            text.Append(System.Globalization.CultureInfo.InvariantCulture, $"    M{schema}: {{type: object, properties: {{a: {{$ref: '#/components/schemas/M{(schema + 1) % 500}'}}, b: {{$ref: '#/components/schemas/M{(schema + 7) % 500}'}}, c: {{type: string}}}}}}\n");
        }

        var read = Quickly(() => reader.Read(Contracts.Inline(text.ToString())));

        Assert.Equal(5000, read.OperationKeys().Count);
    }

    [Fact]
    public void AMutualCycleIsFollowedThroughTheLimitOfNestedReferencesThenKeptWithoutMembers()
    {
        var read = Quickly(() => reader.Read(Contracts.Inline(Referencing("A", "    A: {type: object, properties: {name: {type: string}, b: {$ref: '#/components/schemas/B'}}}\n    B: {type: object, properties: {name: {type: string}, a: {$ref: '#/components/schemas/A'}}}\n"))));

        var schema = read.Operation(new OperationKey("GET /a"))!.Specification.Responses.Answering("200")!.Content()!.Body.Schema!;
        var depth = 0;
        for (; schema.Structure.Members.Properties.Names().Count > 0; depth++)
        {
            schema = schema.Structure.Members.Properties.Schema(depth % 2 == 0 ? "b" : "a") ?? schema.Structure.Members.Properties.Schema("name")!;
        }

        Assert.Equal(ReadingLimits.NestedReferences, depth);
    }

    [Fact]
    public void AnOrderModelThatReferencesItselfThroughItsCustomerIsReadToItsLeavesAndItsCycleCut()
    {
        var contract = Referencing("Order", """
                Order: {type: object, properties: {id: {type: string}, customer: {$ref: '#/components/schemas/Customer'}, lines: {type: array, items: {$ref: '#/components/schemas/Line'}}}}
                Customer: {type: object, properties: {name: {type: string}, address: {$ref: '#/components/schemas/Address'}, orders: {type: array, items: {$ref: '#/components/schemas/Order'}}}}
                Address: {type: object, properties: {street: {type: string}, country: {$ref: '#/components/schemas/Country'}}}
                Country: {type: object, properties: {code: {type: string}}}
                Line: {type: object, properties: {product: {$ref: '#/components/schemas/Product'}}}
                Product: {type: object, properties: {sku: {type: string}, category: {$ref: '#/components/schemas/Category'}}}
                Category: {type: object, properties: {label: {type: string}}}

            """);

        var order = reader.Read(Contracts.Inline(contract)).Operation(new OperationKey("GET /a"))!.Specification.Responses.Answering("200")!.Content()!.Body.Schema!;

        var customer = order.Structure.Members.Properties.Schema("customer")!;
        var address = customer.Structure.Members.Properties.Schema("address")!;
        Assert.Equal(["street", "country"], address.Structure.Members.Properties.Names());
        Assert.Equal(["code"], address.Structure.Members.Properties.Schema("country")!.Structure.Members.Properties.Names());
        var again = customer.Structure.Members.Properties.Schema("orders")!.Structure.Members.Items!;
        Assert.Equal(["id", "customer", "lines"], again.Structure.Members.Properties.Names());
        Assert.Empty(again.Structure.Members.Properties.Schema("customer")!.Structure.Members.Properties.Names());
        var product = order.Structure.Members.Properties.Schema("lines")!.Structure.Members.Items!.Structure.Members.Properties.Schema("product")!;
        Assert.Equal(["sku", "category"], product.Structure.Members.Properties.Names());
        Assert.Equal(["label"], product.Structure.Members.Properties.Schema("category")!.Structure.Members.Properties.Names());
    }

    [Fact]
    public void ADenseGraphWhoseUnrolledSizeIsHugeIsRefusedQuickly()
    {
        var model = new StringBuilder();
        for (var index = 0; index < 260; index++)
        {
            model.Append(System.Globalization.CultureInfo.InvariantCulture, $"    S{index}: {{type: object, properties: {{{string.Join(", ", Enumerable.Range(0, 260).Where(other => other != index).Select(other => $"p{other}: {{$ref: '#/components/schemas/S{other}'}}"))}}}}}\n");
        }

        Quickly(() => Assert.Throws<ContractNotSupportedException>(() => reader.Read(Contracts.Inline(Referencing("S0", model.ToString())))));
    }

    private static string Referencing(string schema, string schemas) =>
        $"openapi: 3.0.3\ninfo: {{title: t, version: '1'}}\npaths:\n  /a:\n    get:\n      responses:\n        '200':\n          description: ok\n          content:\n            application/json:\n              schema: {{$ref: '#/components/schemas/{schema}'}}\ncomponents:\n  schemas:\n{schemas}";

    /// <summary>Runs the read and fails when it takes more than ten seconds: every hostile contract is refused or read at once.</summary>
    private static T Quickly<T>(Func<T> read)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var result = read();
        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(10), "took " + clock.Elapsed);
        return result;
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
