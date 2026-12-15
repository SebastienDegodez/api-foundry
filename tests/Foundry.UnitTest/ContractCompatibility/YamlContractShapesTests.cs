using Foundry.Application.ContractAudits.Published;
using Foundry.Application.ContractAudits;
using Foundry.Infrastructure.ContractCompatibility;

namespace Foundry.UnitTest.ContractCompatibility;

/// <summary>What the shape reader refuses before it walks anything: the limits of the YAML tree it is built on.</summary>
public sealed class YamlContractShapesTests
{
    private const string Head = "openapi: 3.0.3\ninfo: {title: T, version: '1'}\n";

    private readonly YamlContractShapes shapes = new();

    [Fact]
    public void ADocumentNestedBeyondTheLimitIsRefusedAsUnreadableWithoutCrashing()
    {
        var nested = new string('[', 100_000);

        Assert.Equal(ContractNotReadableReason.NotOpenApi, Reason(nested));
        Assert.Equal(ContractNotReadableReason.NotOpenApi, Reason(Head + "x: " + nested));
    }

    [Fact]
    public void AStreamOfSeveralDocumentsIsRefused()
    {
        Assert.Equal(ContractNotReadableReason.NotOpenApi, Reason(Head + "paths: {}\n---\n" + Head + "paths: {}\n"));
    }

    [Fact]
    public void AnAnchorThatLoopsIsRefusedAsAliases()
    {
        Assert.Equal(
            ContractNotReadableReason.Aliases,
            Reason(Head + string.Concat(Enumerable.Range(0, 12).Select(rank => "p" + rank + ": &a" + rank + " {x: 1}\nq" + rank + ": *a" + rank + "\n"))));
    }

    [Fact]
    public void AKeyWrittenTwiceInAMappingTheReaderWalksIsRefusedAsDuplicateKey()
    {
        const string Twice = Head + "paths:\n  /orders:\n    post: {}\n    post: {}\n";

        Assert.Equal(ContractNotReadableReason.DuplicateKey, Reason(Twice));
    }

    [Fact]
    public void ANullEnumValueIsWrittenNull()
    {
        const string Contract = Head + "paths:\n  /a:\n    get:\n      responses:\n        '200':\n          description: ok\n          content:\n            application/json:\n              schema: {type: string, enum: [a, ~, 'x']}\n";

        var facts = shapes.Shape(Contract).Facts.Values.Select(fact => fact.Facet.Value);

        Assert.Contains("null", facts);
        Assert.Contains("a", facts);
    }

    private ContractNotReadableReason Reason(string content) =>
        Assert.Throws<ContractNotReadableException>(() => shapes.Shape(content)).Reason;
}
