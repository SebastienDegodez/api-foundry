using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;

namespace Foundry.UnitTest.PartnerMocks;

/// <summary>
/// A masked field is served nowhere in the mock of a partner (FR-602, AC-02), whatever the contract leaves open where it sits and
/// whatever the example answers: its place is compared by its path, in the response really taken, never by its name alone, since
/// the same name is often shown elsewhere in the operation. What cannot be told withholds the example. The value 987654 is the
/// one of the masked field, wherever a contract or an example writes it.
/// </summary>
public sealed class MaskedFieldsInMockTest
{
    private const string Told = "987654";
    private const string Shown = "7";
    private static readonly OperationKey Pay = new("POST /payments/{id}");

    /// <summary>The schema of an answer whose <c>score</c> is shown at the root and masked under <c>customer</c>.</summary>
    private static string Answer(string customer) => "{type: object, properties: {score: {type: integer}, customer: " + customer + "}}";

    [Theory]
    [InlineData("{type: object, properties: {id: {type: string}, score: {type: integer}}}")]
    [InlineData("{type: object, additionalProperties: true, properties: {id: {type: string}, score: {type: integer}}}")]
    [InlineData("{type: object, additionalProperties: {type: integer}, properties: {id: {type: string}, score: {type: integer}}}")]
    [InlineData("{type: object, additionalProperties: {}, properties: {id: {type: string}, score: {type: integer}}}")]
    [InlineData("{allOf: [{type: object, properties: {id: {type: string}}}, {type: object, additionalProperties: true, properties: {score: {type: integer}}}]}")]
    [InlineData("{properties: {id: {type: string}, score: {type: integer}}, oneOf: [true, {type: object, properties: {score: {type: integer}}}]}")]
    [InlineData("{properties: {id: {type: string}, score: {type: integer}}, anyOf: [{type: object, additionalProperties: true}]}")]
    [InlineData("{$ref: '#/components/schemas/Customer'}")]
    [InlineData("true")]
    public void A_masked_field_is_removed_where_it_sits_even_when_its_object_is_open_and_its_name_is_shown_elsewhere(string customer)
    {
        var files = Written(Json("200", Answer(customer)), Hiding("response 200", "customer.score"), """{"score":7,"customer":{"id":"c-1","score":987654}}""");

        Assert.DoesNotContain(Told, files.Examples, StringComparison.Ordinal);
        Assert.Contains("\"score\":" + Shown, files.Examples, StringComparison.Ordinal);
        Assert.Contains("c-1", files.Examples, StringComparison.Ordinal);
        Assert.Equal(1, files.Counts.Examples);
    }

    [Theory]
    [InlineData("""{"lines":[{"sku":"s-1","cost":987654},{"cost":987654,"parts":[{"cost":987654}]}],"cost":7}""")]
    [InlineData("""{"lines":[{"sku":"s-1","cost":{"amount":987654}}],"cost":7}""")]
    public void A_masked_field_is_removed_from_each_item_of_an_array_open_to_other_fields(string body)
    {
        var schema = "{type: object, properties: {cost: {type: integer}, lines: {type: array, items: {type: object, additionalProperties: {type: string}, properties: {sku: {type: string}, cost: {type: integer}}}}}}";
        var files = Written(Json("200", schema), Hiding("response 200", "lines[].cost"), body);

        Assert.DoesNotContain(Told, files.Examples, StringComparison.Ordinal);
    }

    // The contract lets any other field in: one that bears the name of the masked one, in any form and at any depth, may be it.
    [Theory]
    [InlineData("""{"score":7,"customer":{"id":"c-1","Score":987654}}""")]
    [InlineData("""{"score":7,"customer":{"id":"c-1","extra":{"score":987654}}}""")]
    [InlineData("""{"score":7,"customer":{"id":"c-1","extra":[{"SCORE":987654}]}}""")]
    [InlineData("""{"score":7,"customer":[{"id":"c-1","score":987654}]}""")]
    [InlineData("""{"score":7,"customer":[987654]}""")]
    [InlineData("""{"score":7,"customer":"score=987654"}""")]
    [InlineData("\"score=987654\"")]
    [InlineData("""[{"customer":{"score":987654}}]""")]
    [InlineData("""{"score":7,"customer":{"score":987654},"customer":{"id":"c-1"}}""")]
    public void An_example_where_the_masked_field_cannot_be_told_from_the_rest_is_withheld(string body)
    {
        var files = Written(Json("200", Answer("{type: object, additionalProperties: true, properties: {id: {type: string}, score: {type: integer}}}")), Hiding("response 200", "customer.score"), body);

        Assert.Equal(0, files.Counts.Examples);
        Assert.DoesNotContain(Told, files.Examples, StringComparison.Ordinal);
    }

    [Fact]
    public void An_item_where_the_contract_says_an_object_and_the_reverse_are_withheld()
    {
        var schema = "{type: object, properties: {lines: {type: array, items: {type: object, properties: {cost: {type: integer}}}}}}";

        Assert.Equal(0, Written(Json("200", schema), Hiding("response 200", "lines[].cost"), """{"lines":{"cost":987654}}""").Counts.Examples);
        Assert.Equal(1, Written(Json("200", schema), Hiding("response 200", "lines[].cost"), """{"lines":null}""").Counts.Examples);
    }

    // The response taken is the exact one, else that of its hundred, else the default one: the mask is that of the one taken.
    [Theory]
    [InlineData("200", "200")]
    [InlineData("2XX", "200")]
    [InlineData("2xx", "200")]
    [InlineData("default", "200")]
    [InlineData("4XX", "404")]
    public void A_body_that_is_no_JSON_is_withheld_when_the_response_taken_has_a_masked_field(string declared, string answered)
    {
        const string body = "<answer><customer><score>987654</score></customer></answer>";
        var schema = Answer("{type: object, properties: {score: {type: integer}}}");

        Assert.Equal(0, Written(Content(declared, "application/xml", schema), Hiding("response " + declared, "customer.score"), body, answered).Counts.Examples);
        Assert.Equal(1, Written(Content(declared, "application/xml", schema), Hiding("response 500", "customer.score"), body, answered).Counts.Examples);
    }

    [Theory]
    [InlineData("2XX")]
    [InlineData("default")]
    public void A_JSON_body_is_filtered_by_the_masks_of_the_response_taken(string declared)
    {
        var schema = Answer("{type: object, additionalProperties: true, properties: {score: {type: integer}}}");
        var files = Written(Json(declared, schema), Hiding("response " + declared, "customer.score"), """{"score":7,"customer":{"score":987654}}""");

        Assert.DoesNotContain(Told, files.Examples, StringComparison.Ordinal);
        Assert.Equal(1, files.Counts.Examples);
    }

    // The mask of another response says nothing of the one taken.
    [Fact]
    public void The_masks_of_the_default_response_do_not_touch_the_exact_one()
    {
        var responses = Json("200", Answer("{type: object, properties: {score: {type: integer}}}")) + "\n" + Json("default", "{type: object, properties: {score: {type: integer}}}");
        var files = Written(responses, Hiding("response default", "score"), """{"score":7,"customer":{"score":55}}""");

        Assert.Contains("55", files.Examples, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("body", "customer.score")]
    [InlineData("query", "score")]
    [InlineData("header", "X-Score")]
    [InlineData("path", "id")]
    [InlineData("cookie", "score")]
    public void A_masked_part_of_a_request_is_in_no_request_of_the_mock(string place, string path)
    {
        var files = Written(Json("200", "{type: object, properties: {score: {type: integer}, id: {type: string}}}"), Hiding(place, path), """{"score":7}""", request: Asked(place));

        Assert.DoesNotContain(Told, files.Examples, StringComparison.Ordinal);
        Assert.Equal(1, files.Counts.Examples);
    }

    [Fact]
    public void A_form_that_carries_a_masked_field_is_withheld()
    {
        var asked = Asked("none") with { Body = "note=n&customer.score=987654" };

        Assert.Equal(0, Written(Json("200", "{type: object}"), Hiding("body", "customer.score"), "{}", request: asked).Counts.Examples);
    }

    // The rule says a masked field by its path, and may compare it with a value.
    [Fact]
    public void The_dispatching_rule_of_an_operation_with_a_masked_part_of_its_request_is_not_copied()
    {
        const string rule = "x-microcks-operation: {dispatcher: JSON_BODY, dispatcherRules: '{\"exp\":\"/customer/score\",\"operator\":\"equals\",\"cases\":{\"987654\":\"high\"}}'}";
        var responses = Json("200", "{type: object, properties: {score: {type: integer}}}");

        Assert.DoesNotContain(Told, Written(responses, Hiding("body", "customer.score"), "{}", rule: rule).Contract, StringComparison.Ordinal);
        Assert.Contains("/customer/score", Written(responses, Hiding("response 200", "score"), "{}", rule: rule).Contract, StringComparison.Ordinal);
    }

    // Nothing is masked, and the owner team cannot mask what the contract does not declare: a body that cannot be read as the JSON
    // the contract says is never copied as a text.
    [Theory]
    [InlineData("application/json", "{\"score\":7,\"undeclared\":987654")]
    [InlineData("application/json", """{"score":7,"score":8,"undeclared":987654}""")]
    [InlineData("application/problem+json", "score=7&undeclared=987654")]
    [InlineData("text/plain: {}, application/json", "score=7&undeclared=987654")]
    public void A_body_that_is_not_the_JSON_the_contract_says_is_withheld_even_with_nothing_masked(string media, string body)
    {
        var responses = Content("200", media, "{type: object, properties: {score: {type: integer}}}");
        var files = Written(responses, Domain.Catalogue.PartnerMasks.None, body);

        Assert.Equal(0, files.Counts.Examples);
        Assert.DoesNotContain(Told, files.Examples, StringComparison.Ordinal);
    }

    // As deep as a body is read: nothing is cut in silence.
    [Fact]
    public void A_very_deep_body_is_copied_whole()
    {
        var body = string.Concat(Enumerable.Repeat("{\"next\":", 80)) + "7" + new string('}', 80);
        var files = Written(Json("200", "{type: object, additionalProperties: true}"), Domain.Catalogue.PartnerMasks.None, body);

        Assert.Contains(body, files.Examples, StringComparison.Ordinal);
    }

    /// <summary>A request that carries the value of the masked part at this place, and another value everywhere else.</summary>
    private static ImportedExampleRequest Asked(string place)
    {
        string At(string where) => where == place ? Told : Shown;
        var headers = new Dictionary<string, string> { ["x-score"] = At("header"), ["Cookie"] = "score=" + At("cookie") };
        return new ImportedExampleRequest(Pay.Value, "high", "POST", "/payments/" + At("path"), "score=" + At("query") + "&other=1", headers,
            "{\"note\":\"n\",\"customer\":{\"note\":\"n\",\"score\":" + At("body") + "}}");
    }

    private static string Json(string status, string schema) => Content(status, "application/json", schema);

    private static string Content(string status, string media, string schema) => $"        \"{status}\": {{description: d, content: {{{media}: {{schema: {schema}}}}}}}";

    private static Domain.Catalogue.PartnerMasks Hiding(string place, string path) => Domain.Catalogue.PartnerMasks.Of([new PartnerMask(new MaskedField(Pay, new FieldSpot(place, path)), null)]);

    private static PartnerMockFiles Written(string responses, Domain.Catalogue.PartnerMasks masks, string answer, string status = "200", ImportedExampleRequest? request = null, string rule = "operationId: pay")
    {
        var contract = $$$$"""
            openapi: 3.1.0
            info: {title: acme-payments, version: 2.3.0}
            paths:
              /payments/{id}:
                parameters:
                  - {name: id, in: path, schema: {type: string}}
                  - {name: X-Score, in: header, schema: {type: integer}}
                post:
                  {{{{rule}}}}
                  parameters:
                    - {name: score, in: query, schema: {type: integer}}
                    - {name: x-score, in: header, schema: {type: integer}}
                    - {name: score, in: cookie, schema: {type: integer}}
                    - {name: Cookie, in: header, schema: {type: string}}
                  requestBody:
                    content:
                      application/json:
                        schema:
                          type: object
                          properties:
                            note: {type: string}
                            customer: {type: object, additionalProperties: true, properties: {note: {type: string}, score: {type: integer}}}
                  responses:
            {{{{responses}}}}
            components:
              schemas:
                Customer: {type: object, additionalProperties: true, properties: {id: {type: string}, score: {type: integer}, parent: {$ref: '#/components/schemas/Customer'}}}
            """;
        var example = (request ?? Asked("none")) with { Response = new ImportedExampleResponse(status, answer) };
        return new YamlPartnerMockContracts().Written(new PartnerMockSource(PartnerMockName.Of(new ApiName("acme-payments"), new PartnerCompanyId("lumen-bank")), new ApiVersion("2.3.0"), contract,
            [new PartnerMockOperation(Pay, masks, _ => false, [example])], _ => false, WithheldTypeNames.None))!;
    }
}
