using Foundry.Application.ContractAudits.Published;
using Foundry.Application.ContractAudits;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ContractCorrection;

namespace Foundry.UnitTest.ContractCorrection;

/// <summary>
/// The YAML editor of the minimal patch (E1.15): line endings, final line ending, key quotes and indentation of the
/// siblings, and the places it refuses because they are not written in block YAML or no longer hold what the audit saw.
/// </summary>
public sealed class YamlContractEditorTests
{
    private const string Head = "openapi: 3.0.3\ninfo:\n  title: Order API\n  version: '1.3'\n";
    private static readonly Site PostOrders = Site.Operation(new OperationKey("POST /orders"));

    private readonly YamlContractEditor editor = new();

    [Fact]
    public void KeepsWindowsLineEndingsAndAMissingFinalLineEnding()
    {
        var contract = (Head + "paths:\n  /orders:\n    post:\n      responses:\n        \"201\":\n"
            + "          description: Created").Replace("\n", "\r\n", StringComparison.Ordinal);

        var edited = editor.Edit(contract, [Addition(7)]);

        Assert.Equal(contract + "\r\n        \"400\":\r\n          description: Bad request", edited.Revised);
        Assert.Empty(edited.Refused);
    }

    [Fact]
    public void WritesThePlainKeysAndTheIndentationOfTheSiblings()
    {
        var contract = Head + "paths:\n  /orders:\n    post:\n      responses:\n          201:\n"
            + "              description: |\n                Created,\n                with its number\n"
            + "    get:\n      responses: {}\n";

        var edited = editor.Edit(contract, [Addition(7)]);

        Assert.Equal(
            contract.Replace("with its number\n", "with its number\n          400:\n              description: Bad request\n", StringComparison.Ordinal),
            edited.Revised);
        Assert.Empty(edited.Refused);
    }

    [Fact]
    public void ReplacesAReferenceInAJsonContractButRefusesToAddAResponseThere()
    {
        const string Contract = """
            {"openapi": "3.0.3", "info": {"title": "Order API", "version": "1.3"},
             "paths": {"/orders": {
               "post": {"responses": {"201": {"$ref": "#/components/responses/Creatd"}}}}},
             "components": {"responses": {"Created": {"description": "Created"}}}}
            """;
        IContractEdit replacement = new ReferenceReplacement(
            new Reference("#/components/responses/Creatd", Location.Of(PostOrders, 3)),
            "#/components/responses/Created");
        var addition = Addition(3);

        var edited = editor.Edit(Contract, [replacement, addition]);

        Assert.Equal(Contract.Replace("Creatd", "Created", StringComparison.Ordinal), edited.Revised);
        Assert.Equal([addition], edited.Refused);
    }

    [Fact]
    public void RefusesResponsesWrittenAsAFlowMapping()
    {
        var contract = Head + "paths:\n  /orders:\n    post:\n      responses: {'201': {description: Created}}\n";
        var addition = Addition(7);

        var edited = editor.Edit(contract, [addition]);

        Assert.Equal(contract, edited.Revised);
        Assert.Equal([addition], edited.Refused);
    }

    [Fact]
    public void RefusesAReferenceNoLongerWrittenAtItsLine()
    {
        var contract = Head + "paths:\n  /orders:\n    post:\n      requestBody:\n        content:\n"
            + "          application/json:\n            schema:\n              $ref: '#/components/schemas/Adress'\n"
            + "      responses:\n        '201':\n          description: Created\n";
        IContractEdit moved = new ReferenceReplacement(
            new Reference("#/components/schemas/Adress", Location.Of(PostOrders, 3)), "#/components/schemas/Address");
        var operationMoved = Addition(3);

        var edited = editor.Edit(contract, [moved, operationMoved]);

        Assert.Equal(contract, edited.Revised);
        Assert.Equal([moved, operationMoved], edited.Refused);
    }

    [Fact]
    public void EndsALastResponseWhoseContentIsAnAliasOnItsKeyLine()
    {
        var contract = Head + "paths:\n  /orders:\n    get:\n      responses:\n        '200':\n"
            + "          description: Orders\n          content: &errorContent\n            application/json: {}\n"
            + "    post:\n      responses:\n        '201':\n          description: Created\n        '500':\n"
            + "          description: Error\n          content: *errorContent\n";

        var edited = editor.Edit(contract, [Addition(13)]);

        Assert.Equal(contract + "        '400':\n          description: Bad request\n", edited.Revised);
        Assert.Empty(edited.Refused);
    }

    [Fact]
    public void EndsALastResponseThatIsAnAliasOnItsKeyLine()
    {
        var contract = Head + "x-errors:\n  ise: &ise\n    description: Error\npaths:\n  /orders:\n    post:\n"
            + "      responses:\n        '201':\n          description: Created\n        '500': *ise\n";

        var edited = editor.Edit(contract, [Addition(10)]);

        Assert.Equal(contract + "        '400':\n          description: Bad request\n", edited.Revised);
    }

    [Fact]
    public void RefusesALastResponseWhoseAliasIsWrittenOnTheNextLine()
    {
        var contract = Head + "x-errors:\n  ise: &ise\n    description: Error\npaths:\n  /orders:\n    post:\n"
            + "      responses:\n        '201':\n          description: Created\n        '500':\n          *ise\n";
        var addition = Addition(10);

        var edited = editor.Edit(contract, [addition]);

        Assert.Equal(contract, edited.Revised);
        Assert.Equal([addition], edited.Refused);
    }

    [Fact]
    public void RefusesResponsesOrAnOperationWrittenThroughAnAlias()
    {
        var contract = Head + "x-shared:\n  responses: &responses\n    '201':\n      description: Created\n"
            + "  operation: &operation\n    responses:\n      '201':\n        description: Created\n"
            + "paths:\n  /orders:\n    post:\n      responses: *responses\n    put: *operation\n";
        var post = Addition(15);
        IContractEdit put = new ResponseAddition(Location.Of(Site.Operation(new OperationKey("PUT /orders")), 17), AddedResponse.BadRequest);

        var edited = editor.Edit(contract, [post, put]);

        Assert.Equal(contract, edited.Revised);
        Assert.Equal([post, put], edited.Refused);
    }

    [Fact]
    public void RefusesAReferenceWrittenThroughAnAliasEvenUsedTwice()
    {
        var contract = Head + "x-bad: &bad '#/components/schemas/Adress'\npaths:\n  /orders:\n    post:\n"
            + "      requestBody:\n        content:\n          application/json:\n            schema:\n"
            + "              $ref: *bad\n      responses:\n        '201':\n          description: Created\n"
            + "          content:\n            application/json:\n              schema:\n"
            + "                $ref: *bad\n";
        var first = Reference(13);
        var second = Reference(20);

        var edited = editor.Edit(contract, [first, second]);

        Assert.Equal(contract, edited.Revised);
        Assert.Equal([first, second], edited.Refused);
    }

    [Fact]
    public void RefusesASecondEditOfTheSameReference()
    {
        var contract = Head + "paths:\n  /orders:\n    post:\n      requestBody:\n        content:\n"
            + "          application/json:\n            schema:\n              $ref: '#/components/schemas/Adress'\n"
            + "      responses:\n        '201':\n          description: Created\n";
        var first = Reference(12);
        var again = Reference(12);

        var edited = editor.Edit(contract, [first, again]);

        Assert.Equal(contract.Replace("Adress", "Address", StringComparison.Ordinal), edited.Revised);
        Assert.Equal([again], edited.Refused);
    }

    [Fact]
    public void CutsTheLinesWhereYamlCutsThemAndKeepsTheirBreaks()
    {
        var contract = ReplaceFirst(
            ReplaceFirst(
                Head + "paths:\n  /orders:\n    post:\n      requestBody:\n        content:\n"
                + "          application/json:\n            schema:\n              $ref: '#/components/schemas/Adress'\n"
                + "      responses:\n        '201':\n          description: Created\n",
                "\n",
                "\u2028"),
            "\n",
            "\u0085");

        var edited = editor.Edit(contract, [Reference(12), Addition(7)]);

        Assert.Equal(
            contract.Replace("Adress", "Address", StringComparison.Ordinal) + "        '400':\n          description: Bad request\n",
            edited.Revised);
        Assert.Empty(edited.Refused);
    }

    [Fact]
    public void RefusesAsUnreadableResponsesWhoseKeyIsNotAScalar()
    {
        var contract = Head + "paths:\n  /orders:\n    post:\n      responses:\n        ? [201, 202]\n"
            + "        : description: Created\n";

        Assert.Throws<ContractNotReadableException>(() => editor.Edit(contract, [Addition(7)]));
    }

    [Fact]
    public void RefusesATextNoAuditCouldRead() =>
        Assert.Throws<ContractNotReadableException>(() => editor.Edit("swagger: '2.0'\n", []));

    private static string ReplaceFirst(string text, string old, string replacement) =>
        text[..text.IndexOf(old, StringComparison.Ordinal)] + replacement + text[(text.IndexOf(old, StringComparison.Ordinal) + old.Length)..];

    private static ReferenceReplacement Reference(int line) =>
        new(new Reference("#/components/schemas/Adress", Location.Of(PostOrders, line)), "#/components/schemas/Address");

    private static ResponseAddition Addition(int line) => new(Location.Of(PostOrders, line), AddedResponse.BadRequest);
}
