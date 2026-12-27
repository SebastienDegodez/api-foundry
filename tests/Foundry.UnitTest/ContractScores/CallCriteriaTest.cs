using Foundry.Application.ContractAudits;
using Foundry.Domain.ContractScores;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.ContractScores;

namespace Foundry.UnitTest.ContractScores;

/// <summary>
/// The criteria « call » and « recover » of the grid, each at its frontier, on the text of a contract: what earns the points,
/// what loses them, and what leaves the total.
/// </summary>
public sealed class CallCriteriaTest
{
    private const string Quote = "content: { application/json: { schema: { $ref: '#/components/schemas/Quote' } } }";
    private const string Error = "content: { application/json: { schema: { $ref: '#/components/schemas/Error' } } }";
    private const string Problem = "content: { application/problem+json: {} }";

    [Theory]
    [InlineData("get", $"'200': {{ {Quote} }}", 10)]
    [InlineData("get", "'200': { content: { application/json: { schema: { type: object } } } }", 10)]
    [InlineData("get", "'200': { content: { application/json: {} } }", 0)]
    [InlineData("get", "'200': { content: { image/png: {} } }", 10)]
    [InlineData("get", $"'200': {{ {Quote} }}, '206': {{ content: {{ application/json: {{}} }} }}", 0)]
    [InlineData("get", $"2XX: {{ {Quote} }}", 10)]
    [InlineData("get", "'200': { description: The quote }", 0)]
    [InlineData("post", "'200': { description: Done }", 10)]
    [InlineData("get", "'204': { description: Nothing }", 10)]
    [InlineData("get", $"'404': {{ {Error} }}", 0)]
    [InlineData("get", $"default: {{ {Quote} }}", 0)]
    public void A_success_is_described_or_not(string method, string responses, int earned) =>
        Assert.Equal(new Points(earned, 10), PointsOn("described-success", Operation(method, responses)));

    [Theory]
    [InlineData("servers: [{ url: 'https://quotes.example.test/v1' }]", 5)]
    [InlineData("servers: [{ url: 'HTTP://localhost:8080' }]", 5)]
    [InlineData("servers: [{ url: /v1 }]", 0)]
    [InlineData("servers: [{ url: quotes.example.test }]", 0)]
    [InlineData("servers: [{ url: 'https://' }]", 0)]
    [InlineData("servers: [{ url: 'https://quotes.example.test' }, { url: /v1 }]", 2)]
    [InlineData("servers: [{ url: '{scheme}://quotes.example.test', variables: { scheme: { default: https } } }]", 5)]
    [InlineData("servers: [{ url: '{base}/v1', variables: { base: { default: '' } } }]", 0)]
    [InlineData("servers: []", 0)]
    [InlineData("tags: []", 0)]
    public void An_address_is_complete_or_not(string servers, int earned) =>
        Assert.Equal(new Points(earned, 5), PointsOn("complete-address", Operation("get", "'204': {}"), servers));

    [Theory]
    [InlineData("/quotes: { servers: [{ url: 'https://quotes.example.test' }], get: { responses: { '204': {} } } }")]
    [InlineData("/quotes: { get: { servers: [{ url: 'https://quotes.example.test' }], responses: { '204': {} } } }")]
    public void A_path_or_an_operation_gives_its_own_address(string path) => Assert.Equal(new Points(5, 5), PointsOn("complete-address", path));

    [Theory]
    [InlineData("get", 0)]
    [InlineData("head", 0)]
    [InlineData("delete", 0)]
    [InlineData("post", 5)]
    [InlineData("put", 5)]
    [InlineData("patch", 5)]
    public void A_body_has_a_meaning_for_its_method_or_not(string method, int earned) =>
        Assert.Equal(new Points(earned, 5), PointsOn("methods-as-defined", $"/quotes: {{ {method}: {{ requestBody: {{ {Quote} }}, responses: {{ '204': {{}} }} }} }}"));

    [Theory]
    [InlineData("/quotes/{quoteId}/cancel", 10)]
    [InlineData("/updates", 10)]
    [InlineData("/getaways", 10)]
    [InlineData("/created-quotes", 10)]
    [InlineData("/getQuote", 0)]
    [InlineData("/GetQuote", 0)]
    [InlineData("/v1/create-quote", 0)]
    [InlineData("/quotes/update", 0)]
    [InlineData("/quotes/delete_all", 0)]
    public void A_path_names_a_resource_or_an_action(string path, int earned) =>
        Assert.Equal(new Points(earned, 10), PointsOn("paths-without-verb", $"{path}: {{ get: {{ responses: {{ '204': {{}} }} }} }}"));

    [Theory]
    [InlineData("'400': {}, '404': {}", 10)]
    [InlineData("4XX: {}", 10)]
    [InlineData("'404': {}", 5)]
    [InlineData("default: {}", 0)]
    public void The_expected_errors_are_those_of_the_audit(string errors, int earned) => Assert.Equal(
        new Points(earned, 10),
        PointsOn("declared-errors", $"/quotes/{{quoteId}}: {{ put: {{ requestBody: {{ {Quote} }}, responses: {{ '204': {{}}, {errors} }} }} }}"));

    [Fact]
    public void An_operation_that_expects_no_error_is_not_judged_on_them() => Assert.Null(PointsOn("declared-errors", Operation("get", "'204': {}")));

    [Theory]
    [InlineData($"'400': {{ {Problem} }}, '404': {{ {Problem} }}", 10)]
    [InlineData("'400': { content: { application/json: {}, 'application/problem+json; charset=utf-8': {} } }", 10)]
    [InlineData($"'400': {{ {Problem} }}, '401': {{ description: Sign in }}", 10)]
    [InlineData($"'400': {{ {Error} }}, '500': {{ {Error} }}", 5)]
    [InlineData($"default: {{ {Error} }}", 5)]
    [InlineData($"'400': {{ {Error} }}, '404': {{ {Quote} }}", 0)]
    [InlineData($"'400': {{ {Error} }}, '404': {{ {Problem} }}", 0)]
    [InlineData("'400': { content: { application/json: { schema: { type: object } } } }", 0)]
    [InlineData("'400': { description: Refused }", 0)]
    [InlineData("'204': {}", 0)]
    public void The_errors_are_stable_or_not(string responses, int earned) =>
        Assert.Equal(new Points(earned, 10), PointsOn("stable-errors", Operation("get", responses)));

    // Three operations: the standard format, the schema two errors share, and another schema one error alone follows.
    [Fact]
    public void The_shared_schema_is_the_one_most_errors_follow()
    {
        var points = PointsOn("stable-errors", $$"""
            /a: { get: { responses: { '400': { {{Quote}} } } } }
              /b: { get: { responses: { '400': { {{Error}} }, '404': { {{Error}} } } } }
              /c: { get: { responses: { '400': { {{Problem}} } } } }
            """);

        Assert.Equal(new Points(5, 10), points);
    }

    [Theory]
    [InlineData("post", "'201': {}", "{ name: Idempotency-Key, in: header }", 5)]
    [InlineData("post", "'202': {}", "{ name: x_idempotence_id, in: query }", 5)]
    [InlineData("post", "'201': {}", "{ name: X-Request-Id, in: header }", 0)]
    [InlineData("post", "'200': {}", "{ name: Idempotency-Key, in: header }", null)]
    [InlineData("put", "'201': {}", "{ name: Idempotency-Key, in: header }", null)]
    public void A_creation_may_be_tried_again_or_not(string method, string responses, string parameter, int? earned)
    {
        var expected = earned is { } points ? new Points(points, 5) : null;

        Assert.Equal(expected, PointsOn("idempotent-creations", $"/quotes: {{ {method}: {{ parameters: [{parameter}], responses: {{ {responses} }} }} }}"));
        Assert.Equal(expected, PointsOn("idempotent-creations", $"/quotes: {{ parameters: [{parameter}], {method}: {{ responses: {{ {responses} }} }} }}"));
    }

    [Theory]
    [InlineData("post", "'429': {}", 5)]
    [InlineData("put", "4XX: {}", 5)]
    [InlineData("patch", "'400': {}", 0)]
    [InlineData("delete", "'204': {}", 0)]
    [InlineData("get", "'204': {}", null)]
    public void A_write_tells_its_limit_or_not(string method, string responses, int? earned) =>
        Assert.Equal(earned is { } points ? new Points(points, 5) : null, PointsOn("call-limit", Operation(method, responses)));

    [Theory]
    [InlineData("'202': { headers: { location: { schema: { type: string } } } }", 5)]
    [InlineData("'202': { links: { followed: { operationId: read } } }", 5)]
    [InlineData("'202': { headers: { X-Trace: { schema: { type: string } } } }", 0)]
    [InlineData("'202': {}", 0)]
    [InlineData("'201': {}", null)]
    public void A_work_not_done_yet_is_followed_or_not(string responses, int? earned) =>
        Assert.Equal(earned is { } points ? new Points(points, 5) : null, PointsOn("followed-work", Operation("post", responses)));

    [Fact]
    public void A_code_the_grid_does_not_hold_has_no_family() =>
        Assert.Equal((CriterionFamily.Recover, null), (ScoringGrid.FamilyOf("call-limit"), ScoringGrid.FamilyOf("retired")));

    private static string Operation(string method, string responses) => $"/quotes: {{ {method}: {{ responses: {{ {responses} }} }} }}";

    /// <summary>The points of a contract with these paths on a criterion, whoever it is counted for; none when it leaves the total.</summary>
    private static Points? PointsOn(string criterion, string paths, string servers = "tags: []")
    {
        var contract = new OpenApiContractReadings(new ContractExpectedErrors(ContractAuditsModule.Outlines())).Read($$"""
            openapi: 3.0.3
            info: { title: Quotes, version: "1" }
            {{servers}}
            paths:
              {{paths}}
            components:
              schemas:
                Quote: { type: object, required: [price], properties: { price: { type: number } } }
                Error: { type: object, properties: { code: { type: string } } }
            """, TestContext.Current.CancellationToken);
        var score = ScoringGrid.Score(Assert.IsType<ContractToScore>(contract));
        return score.Agents.Criteria.Concat(score.Humans.Criteria).FirstOrDefault(points => points.Criterion == criterion)?.Points;
    }
}
