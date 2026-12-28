using Foundry.Application.ContractAudits.Published;
using Foundry.Infrastructure.ContractCompatibility;

namespace Foundry.UnitTest.OperationAnswers;

/// <summary>A response too deep, or past the most fields Foundry reads of the responses, is said unreadable; the contract is still described, and the other responses with it.</summary>
public sealed class UnreadableAnswersTest
{
    [Fact]
    public void A_response_nested_too_deep_is_said_unreadable_beside_the_one_that_reads()
    {
        var levels = Enumerable.Range(1, 70).Select(level => "    D" + level + ": {type: object, properties: {a: {$ref: '#/components/schemas/D" + (level + 1) + "'}}}\n");

        var operation = Described("'200': {description: Deep, content: {application/json: {schema: {$ref: '#/components/schemas/D1'}}}}\n        '400': {description: Refused, content: {application/json: {schema: {type: object, properties: {code: {type: string}}}}}}", "components:\n  schemas:\n    D71: {type: string}\n" + string.Concat(levels));

        Assert.Equal([("200", "Deep", false), ("400", "Refused", true)], operation.Answers.Select(answer => (answer.Status, answer.Description, answer.Readable)));
        Assert.Equal([("response 400", "code")], operation.ResponseFields.Select(field => (field.Place, field.Name)));
    }

    [Fact]
    public void A_response_past_the_most_fields_read_is_said_unreadable_and_the_operation_is_described()
    {
        // Each level refers ten times to the next one: 11,110 fields for the first response, 1,110 for the second.
        var levels = Enumerable.Range(1, 4).Select(level =>
            "    L" + level + ": {type: object, properties: {" + string.Join(", ", Enumerable.Range(0, 10).Select(index => "f" + index + ": {$ref: '#/components/schemas/L" + (level + 1) + "'}")) + "}}\n");

        var operation = Described("'200': {description: Some, content: {application/json: {schema: {$ref: '#/components/schemas/L2'}}}}\n        '201': {description: Many, content: {application/json: {schema: {$ref: '#/components/schemas/L1'}}}}", "components:\n  schemas:\n    L5: {type: string}\n" + string.Concat(levels));

        Assert.Equal([("200", true), ("201", false)], operation.Answers.Select(answer => (answer.Status, answer.Readable)));
        Assert.Equal(1110, operation.ResponseFields.Count);
    }

    /// <summary>None of them keeps the contract from being described, nor is read in part as if it were whole.</summary>
    [Theory]
    [InlineData("{description: a, description: b, content: {application/json: {schema: {type: string}}}}")]
    [InlineData("{description: a, content: {application/json: {schema: {type: string}}, application/json: {schema: {type: string}}}}")]
    [InlineData("{description: a, content: {application/json: {schema: {type: object, type: object}}}}")]
    [InlineData("{description: a, content: {application/json: {schema: {type: array, items: {$ref: 'other.yaml#/Refund'}}}}}")]
    [InlineData("{description: a, content: {application/json: {schema: {allOf: [{$ref: 'other.yaml#/Refund'}, {properties: {a: {type: string}}}]}}}}")]
    [InlineData("{$ref: '#/components/responses/Nothing'}")]
    public void A_response_written_twice_or_partly_elsewhere_is_said_unreadable(string response)
    {
        var operation = Described("'200': " + response + "\n        '400': {description: Refused}");

        Assert.Equal([("200", false), ("400", true)], operation.Answers.Select(answer => (answer.Status, answer.Readable)));
        Assert.Empty(operation.ResponseFields);
    }

    [Theory]
    [InlineData("{$ref: '#/components/responses/First'}")]
    [InlineData("{description: Refund, content: {x-note: hi, application/json: {schema: {type: object, properties: {id: {type: string}}}}}}")]
    [InlineData("{description: Refund, content: {application/json: {schema: {$ref: '#/components/schemas/Tree'}}}}")]
    public void A_response_the_contract_holds_is_read_through_its_references_and_beside_its_extensions(string response)
    {
        var operation = Described("'200': " + response, "components:\n  responses:\n    First: {$ref: '#/components/responses/Second'}\n    Second: {description: Refund, content: {application/json: {schema: {$ref: '#/components/schemas/Refund'}}}}\n"
            + "  schemas:\n    Refund: {type: object, properties: {id: {type: string}}}\n    Tree: {allOf: [{$ref: '#/components/schemas/Refund'}, {$ref: '#/components/schemas/Tree'}]}\n");

        var answer = Assert.Single(operation.Answers);
        Assert.True(answer.Readable);
        Assert.Contains("id", operation.ResponseFields.Select(field => field.Name));
    }

    private static DescribedOperation Described(string responses, string components = "") => Assert.Single(new YamlContractDescriptions().Operations(
        "openapi: 3.0.3\ninfo: {title: a, version: '1'}\npaths:\n  /a:\n    get:\n      responses:\n        " + responses + "\n" + components).Operations);
}
