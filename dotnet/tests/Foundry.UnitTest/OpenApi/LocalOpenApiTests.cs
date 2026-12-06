using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Infrastructure.OpenApi;

namespace Foundry.UnitTest.OpenApi;

/// <summary>
/// A contract is hostile input (§11 Isolation): a <c>$ref</c> to a URL or to a file of the server is never followed. The Java
/// adapter scans the text and counts the requests a local server receives; this reader has no loader, no HTTP client and no file
/// access, so what remains to prove is the scan (the reference that leaves the document is refused, naming it) and that the reader
/// refuses it. Port of <c>LocalOpenApiTest</c> with the same probes, read where they are in the Java tree.
/// </summary>
public sealed class LocalOpenApiTests
{
    private const string Hostile = "foundry-infrastructure/src/test/resources/openapi/hostile/";
    private const string Legitimate = "foundry-infrastructure/src/test/resources/openapi/legitimate/";
    private const string Server = "http://127.0.0.1:9";
    private const string External = "external $ref not followed: ";

    public static TheoryData<string> Probes() =>
    [
        "A", "C", "CB-default", "CB-example", "CB-x-cb", "CB-comp", "D", "DISC", "EXV", "G", "H", "I", "B-comp", "B-hdr", "B-links", "B-misc",
        "B-propnames", "B-tag", "B-uni.json", "P1", "P1f", "P1u", "P1r", "P2", "P3",
    ];

    [Fact]
    public void ARemoteReferenceIsNeverFollowedAndRefusesTheDocument()
    {
        var remote = Server + "/remote.json";
        var contract = Contract(remote);

        Assert.Equal(External + remote, LocalOpenApi.Refusal(contract));
        Assert.Throws<ContractNotSupportedException>(() => new SwaggerContractReader().Read(new ContractDocument("api.yaml", contract)));
    }

    [Fact]
    public void AFileReferenceIsNeverRead()
    {
        var secret = Path.Combine(Path.GetTempPath(), "local.json");
        foreach (var reference in new[] { secret, "file://" + secret, "local.json", "../local.json#/x" })
        {
            Assert.Equal(External + reference, LocalOpenApi.Refusal(Contract(reference)));
            Assert.Throws<ContractNotSupportedException>(() => new SwaggerContractReader().Read(new ContractDocument("api.yaml", Contract(reference))));
        }
    }

    [Fact]
    public void InternalReferencesAreResolved()
    {
        const string contract = """
            openapi: 3.0.3
            info: {title: t, version: '1'}
            paths:
              /x:
                get:
                  responses:
                    '200':
                      description: ok
                      content:
                        application/json:
                          schema: {$ref: '#/components/schemas/Item'}
            components:
              schemas:
                Item: {type: object, properties: {id: {type: string}}}
            """;

        Assert.Null(LocalOpenApi.Refusal(contract));
        Assert.Contains("{id:", OpenApiOutline.Of(contract, "api.yaml"), StringComparison.Ordinal);
    }

    [Fact]
    public void AReferenceWrittenInAnExampleADefaultOrAnExtensionIsDataNotARefusal()
    {
        const string contract = """
            openapi: 3.1.0
            info: {title: t, version: '1'}
            paths:
              /x:
                get:
                  parameters:
                    - name: q
                      in: query
                      schema: {type: object, default: {$ref: 'http://127.0.0.1:9/default'}}
                      example: {$ref: 'http://127.0.0.1:9/parameter'}
                  responses:
                    '200':
                      description: ok
                      content:
                        application/json:
                          schema:
                            type: object
                            examples: [{$ref: 'http://127.0.0.1:9/listed'}]
                            properties:
                              link: {type: object, example: {$ref: '../link.json'}}
                          examples:
                            linked:
                              value: {$ref: 'http://127.0.0.1:9/value'}
            """;

        Assert.Null(LocalOpenApi.Refusal(contract));
        Assert.StartsWith("API t 1\nOP ", OpenApiOutline.Of(contract, "api.yaml"), StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(Probes))]
    public void TheScanRefusesEveryProbeThatLeavesTheDocument(string probe)
    {
        var contract = ProbeText(probe);

        Assert.StartsWith(External, LocalOpenApi.Refusal(contract), StringComparison.Ordinal);
        Assert.Equal("REFUSED\n", OpenApiOutline.Of(contract, "api.yaml"));
    }

    [Theory]
    [InlineData("L-alias")]
    [InlineData("L-merge")]
    [InlineData("L-props")]
    public void ALegitimateContractIsReadAsSwaggerParserReadsIt(string name)
    {
        var contract = RepositoryFiles.Read(Legitimate + name + ".yaml");

        Assert.Null(LocalOpenApi.ExternalReference(contract));
        Assert.StartsWith("API ", OpenApiOutline.Of(contract, name + ".yaml"), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("P1")]
    [InlineData("P1f")]
    [InlineData("P1u")]
    [InlineData("P1r")]
    [InlineData("P2")]
    [InlineData("P3")]
    public void APropertyNamedLikeExampleDataIsStillRead(string name) =>
        Assert.NotNull(LocalOpenApi.ExternalReference(ProbeText(name)));

    [Fact]
    public void ADiscriminatorMapsOnlyInsideTheDocument()
    {
        foreach (var mapping in new[] { "'#/components/schemas/X'", "X" })
        {
            Assert.Null(LocalOpenApi.ExternalReference(Discriminated(mapping)));
        }

        foreach (var mapping in new[] { "'../x.json'", "'x.yaml'", "'http://127.0.0.1:9/x'", "'/etc/x'" })
        {
            Assert.NotNull(LocalOpenApi.ExternalReference(Discriminated(mapping)));
        }
    }

    [Fact]
    public void UnderCallbacksNothingIsExampleData()
    {
        foreach (var expression in new[] { "default", "example", "examples", "x-cb", "value" })
        {
            var contract = """
                callbacks:
                  cb:
                    EXPRESSION:
                      post: {requestBody: {content: {application/json: {schema: {$ref: '../c.json'}}}}}
                """;

            Assert.Equal("../c.json", LocalOpenApi.ExternalReference(contract));
        }

        Assert.Equal("../e.json", LocalOpenApi.ExternalReference("info: {x-e: {$ref: '../e.json'}}"));
    }

    [Fact]
    public void ASchemaNamedLikeAnExampleIsStillRead()
    {
        foreach (var named in new[] { "properties: {example: {$ref: '../a.json'}}", "properties: {x-link: {$ref: '../a.json'}}", "properties: {default: {$ref: '../a.json'}}" })
        {
            var contract = $$"""
                openapi: 3.0.3
                info: {title: t, version: '1'}
                paths: {}
                components:
                  schemas:
                    Order:
                      type: object
                      {{named}}
                """;

            Assert.Equal(External + "../a.json", LocalOpenApi.Refusal(contract));
        }

        Assert.Equal("../b.json", LocalOpenApi.ExternalReference("""
            components:
              schemas:
                example: {$ref: '../b.json'}
            """));
    }

    [Fact]
    public void TheExternalReferenceNamedIsCutAndAnUnreadableTextNamesNone()
    {
        Assert.Equal(new string('h', 200), LocalOpenApi.ExternalReference(Contract(new string('h', 300))));
        Assert.Null(LocalOpenApi.ExternalReference("[: not yaml"));
        Assert.Null(LocalOpenApi.ExternalReference(Contract("#/components/schemas/Item")));
    }

    [Fact]
    public void ADocumentThatIsNoYamlIsRefusedBeforeItIsRead() =>
        Assert.Throws<ContractNotSupportedException>(() => new SwaggerContractReader().Read(new ContractDocument("api.yaml", "[: not yaml")));

    private static string ProbeText(string name) =>
        RepositoryFiles.Read(Hostile + (name.Contains('.', StringComparison.Ordinal) ? name : name + ".yaml"))
            .Replace("${server}", Server, StringComparison.Ordinal)
            .Replace("${file}", Path.Combine(Path.GetTempPath(), "leak.json"), StringComparison.Ordinal);

    private static string Discriminated(string mapping) => """
        components:
          schemas:
            X: {type: object}
            Y:
              oneOf: [{$ref: '#/components/schemas/X'}]
              discriminator: {propertyName: k, mapping: {x: MAPPING}}
        """.Replace("MAPPING", mapping, StringComparison.Ordinal);

    private static string Contract(string reference) => $$"""
        openapi: 3.0.3
        info: {title: t, version: '1'}
        paths:
          /x:
            get:
              responses:
                '200':
                  description: ok
                  content:
                    application/json:
                      schema:
                        $ref: '{{reference}}'
        """;
}
