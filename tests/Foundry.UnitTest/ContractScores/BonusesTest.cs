using Foundry.Application.ContractAudits;
using Foundry.Domain.ContractScores;
using Foundry.Domain.ContractScores.Contract;
using Foundry.Domain.ContractScores.Grid;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.ContractScores;
using Foundry.Infrastructure.ContractScores.Contract;

namespace Foundry.UnitTest.ContractScores;

/// <summary>The bonuses of the grid, each at its frontier, on the text of a contract: what gives the 2 points, and what does not.</summary>
public sealed class BonusesTest
{
    private const string Rows = "'200': { content: { application/json: { schema: { type: array, items: { type: number } } } } }";
    private const string Tagged = "'200': { headers: { ETag: {} } }";

    [Theory]
    [InlineData($"get: {{ parameters: [{{ name: page_size, in: query }}], responses: {{ {Rows} }} }}", true)]
    [InlineData("get: { parameters: [{ name: $top, in: query }], responses: { '200': {} } }", true)]
    [InlineData($"get: {{ parameters: [{{ name: colour, in: query }}], responses: {{ {Rows} }} }}", false)]
    [InlineData($"get: {{ parameters: [{{ name: Limit, in: query }}], responses: {{ {Rows} }} }} }}, /rates: {{ get: {{ responses: {{ {Rows} }} }}", false)]
    [InlineData($"post: {{ parameters: [{{ name: limit, in: query }}], responses: {{ {Rows} }} }}", false)]
    [InlineData("get: { parameters: [{ name: limit, in: path, required: true }], responses: { '200': {} } }", false)]
    [InlineData("get: { responses: { '200': { content: { application/json: { schema: { type: object } } } } } }", false)]
    public void Every_list_is_given_part_by_part_or_not(string path, bool given) => Assert.Equal(given, Gives("paged-lists", path));

    [Theory]
    [InlineData("post: { parameters: [{ name: dryRun, in: query }], responses: { '201': {} } }", true)]
    [InlineData("delete: { parameters: [{ name: X-Dry-Run, in: header }], responses: { '204': {} } }", true)]
    [InlineData("patch: { parameters: [{ name: validate_only, in: query }], responses: { '204': {} } }", true)]
    [InlineData("get: { parameters: [{ name: dryRun, in: query }], responses: { '200': {} } }", false)]
    [InlineData("post: { parameters: [{ name: drying, in: query }], responses: { '201': {} } }", false)]
    public void A_change_can_be_tried_or_not(string path, bool given) => Assert.Equal(given, Gives("dry-run", path));

    [Theory]
    [InlineData("oauth: { type: oauth2, flows: { authorizationCode: { authorizationUrl: 'https://a.test', tokenUrl: 'https://a.test', scopes: {} } } }", true)]
    [InlineData("oauth: { type: oauth2, flows: { clientCredentials: { tokenUrl: 'https://a.test', scopes: {} } } }", false)]
    [InlineData("key: { type: apiKey, in: header, name: X-Key }", false)]
    public void An_agent_acts_for_a_person_or_not(string scheme, bool given) =>
        Assert.Equal(given, Gives("acting-for-a-person", components: $"securitySchemes: {{ {scheme} }}"));

    [Theory]
    [InlineData($"get: {{ responses: {{ {Tagged} }} }}, put: {{ parameters: [{{ name: If-Match, in: header }}], responses: {{ '204': {{}} }} }}", true)]
    [InlineData($"get: {{ parameters: [{{ name: If-Match, in: header }}], responses: {{ {Tagged} }} }}", false)]
    [InlineData($"get: {{ responses: {{ {Tagged} }} }}", false)]
    [InlineData("put: { parameters: [{ name: If-Match, in: header }], responses: { '204': {} } }", false)]
    public void A_change_is_protected_from_overwriting_or_not(string path, bool given) => Assert.Equal(given, Gives("protected-changes", path));

    [Theory]
    [InlineData("retry-delay", "headers: { retry-after: {} }", true)]
    [InlineData("retry-delay", "headers: { X-Retry: {} }", false)]
    [InlineData("call-pace", "headers: { RateLimit-Policy: {} }", true)]
    [InlineData("call-pace", "headers: { X-RateLimit-Limit: {} }", false)]
    [InlineData("linked-operations", "links: { next: { operationId: read } }", true)]
    [InlineData("linked-operations", "headers: { Location: {} }", false)]
    public void An_answer_says_more_or_not(string bonus, string answer, bool given) =>
        Assert.Equal(given, Gives(bonus, $"get: {{ operationId: read, responses: {{ '204': {{}}, '429': {{ {answer} }} }} }}"));

    [Fact]
    public void An_API_that_calls_back_sends_events() =>
        Assert.True(Gives("events", "post: { callbacks: { done: { '{$request.body#/url}': { post: { responses: { '204': {} } } } } }, responses: { '202': {} } }"));

    [Fact]
    public void An_API_with_webhooks_sends_events() =>
        Assert.True(Gives("events", document: "webhooks: { done: { post: { responses: { '204': {} } } } }"));

    [Theory]
    [InlineData("contact", "contact: { email: api@example.test }", true)]
    [InlineData("contact", "contact: { url: 'https://example.test' }", true)]
    [InlineData("contact", "contact: { name: The team }", false)]
    [InlineData("contact", "contact: { name: The team, url: '' }", false)]
    [InlineData("terms-of-use", "termsOfService: ''", false)]
    [InlineData("terms-of-use", "license: { name: MIT }", true)]
    [InlineData("terms-of-use", "termsOfService: 'https://example.test/terms'", true)]
    [InlineData("terms-of-use", "license: { name: ' ' }", false)]
    public void An_API_tells_who_to_ask_and_on_which_terms_or_not(string bonus, string info, bool given) => Assert.Equal(given, Gives(bonus, info: info));

    [Theory]
    [InlineData("guide", "externalDocs: { url: 'https://example.test/guide' }", true)]
    [InlineData("guide", "externalDocs: { url: '' }", false)]
    [InlineData("described-servers", "servers: [{ url: 'https://a.test', description: Real }, { url: 'https://b.test', description: Test }]", true)]
    [InlineData("described-servers", "servers: [{ url: 'https://a.test', description: Real }, { url: 'https://b.test' }]", false)]
    public void A_document_guides_its_reader_or_not(string bonus, string document, bool given) => Assert.Equal(given, Gives(bonus, document: document));

    [Fact]
    public void A_bare_contract_gives_no_bonus()
    {
        var score = Score();

        Assert.DoesNotContain([.. score.Agents.Criteria, .. score.Humans.Criteria], points => ScoringGrid.FamilyOf(points.Criterion) is CriterionFamily.Bonus);
    }

    [Theory]
    [InlineData("get: { tags: [quotes], responses: { '204': {} } }", true)]
    [InlineData("get: { tags: [quotes], responses: { '204': {} } }, put: { responses: { '204': {} } }", false)]
    public void Every_operation_is_in_a_group_or_not(string path, bool given) => Assert.Equal(given, Gives("grouped-operations", path));

    [Theory]
    [InlineData("a: { type: http, scheme: bearer, description: Ask the desk for a token. }", true)]
    [InlineData("a: { type: http, scheme: bearer, description: Ask the desk. }, b: { type: http, scheme: basic }", false)]
    public void The_authentication_is_explained_or_not(string schemes, bool given) =>
        Assert.Equal(given, Gives("explained-access", components: $"securitySchemes: {{ {schemes} }}"));

    [Theory]
    [InlineData("claimId, paidAmount, kind", true)]
    [InlineData("claim_id, paid_amount, _links", true)]
    [InlineData("claim-id, paid-amount", true)]
    [InlineData("ClaimId, Kind", true)]
    [InlineData("claimId, paid_amount", false)]
    [InlineData("claimId, Kind", false)]
    [InlineData("claim-id, claim_id", false)]
    [InlineData("kind, status", false)]
    public void The_fields_are_named_alike_or_not(string names, bool given)
    {
        var properties = string.Join(", ", names.Split(", ").Select(name => name + ": { type: string }"));

        Assert.Equal(given, Gives("consistent-names", components: $"schemas: {{ Claim: {{ type: object, properties: {{ {properties} }} }} }}"));
    }

    // The names of the headers follow HTTP: they never spoil those of the contract.
    [Fact]
    public void The_name_of_a_header_does_not_count() => Assert.True(Gives(
        "consistent-names",
        "get: { parameters: [{ name: X-Trace-Id, in: header }, { name: session_id, in: cookie }, { name: claimId, in: query }], responses: { '204': {} } }"));

    private static bool Gives(string bonus, string path = "get: { responses: { '204': {} } }", string document = "tags: []", string info = "description: Quotes", string components = "schemas: {}")
    {
        var score = Score(path, document, info, components);
        return score.Agents.Criteria.Concat(score.Humans.Criteria).SingleOrDefault(points => points.Criterion == bonus)?.Points == new Points(2, 0);
    }

    private static ContractScore Score(string path = "get: { responses: { '204': {} } }", string document = "tags: []", string info = "description: Quotes", string components = "schemas: {}")
    {
        var contract = new OpenApiContractReadings(new ContractExpectationsReads(ContractAuditsModule.Outlines())).Read($$"""
            openapi: 3.1.0
            info: { title: Quotes, version: "1", {{info}} }
            {{document}}
            paths: { /quotes: { {{path}} } }
            components: { {{components}} }
            """, TestContext.Current.CancellationToken);
        return ScoringGrid.Score(Assert.IsType<ContractToScore>(contract));
    }
}
