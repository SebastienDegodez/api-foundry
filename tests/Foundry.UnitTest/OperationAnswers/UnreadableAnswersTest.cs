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

    private static DescribedOperation Described(string responses, string components = "") => Assert.Single(new YamlContractDescriptions().Operations(
        "openapi: 3.0.3\ninfo: {title: a, version: '1'}\npaths:\n  /a:\n    get:\n      responses:\n        " + responses + "\n" + components).Operations);
}
