using Foundry.Application.ContractAudits;
using Foundry.Domain.ContractScores;
using Foundry.Domain.ContractScores.Contract;
using Foundry.Domain.ContractScores.Grid;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.ContractScores;
using Foundry.Infrastructure.ContractScores.Contract;

namespace Foundry.UnitTest.ContractScores;

/// <summary>The criteria of the grid, each at its frontier, on the text of a contract: what earns every point, what does not, and what is not judged.</summary>
public sealed class CriteriaAtTheirFrontierTest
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
    public void An_answer_says_more_or_not(string criterion, string answer, bool given) =>
        Assert.Equal(given, Gives(criterion, $"post: {{ operationId: read, responses: {{ '201': {{}}, '429': {{ {answer} }} }} }}"));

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
    public void An_API_tells_who_to_ask_and_on_which_terms_or_not(string criterion, string info, bool given) => Assert.Equal(given, Gives(criterion, info: info));

    [Theory]
    [InlineData("guide", "externalDocs: { url: 'https://example.test/guide' }", true)]
    [InlineData("guide", "externalDocs: { url: '' }", false)]
    [InlineData("described-servers", "servers: [{ url: 'https://a.test', description: Real }, { url: 'https://b.test', description: Test }]", true)]
    [InlineData("described-servers", "servers: [{ url: 'https://a.test', description: Real }, { url: 'https://b.test' }]", false)]
    public void A_document_guides_its_reader_or_not(string criterion, string document, bool given) => Assert.Equal(given, Gives(criterion, document: document));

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

    [Theory]
    [InlineData("createdAt: { type: string, format: date-time }", 5)]
    [InlineData("birth_date: { type: string, format: date }", 5)]
    [InlineData("birth-date: { type: string, pattern: '^[0-9]{8}$' }", 5)]
    [InlineData("validFrom: { type: string, format: date }", 5)]
    [InlineData("validFrom: { type: string, format: date-time }", 5)]
    [InlineData("createdAt: { type: string }", 0)]
    [InlineData("createdAt: { type: string, maxLength: 20 }", 0)]
    [InlineData("date: { type: string }", 0)]
    [InlineData("DATE: { type: string }", 0)]
    [InlineData("dateOfBirth: { type: string }", 0)]
    [InlineData("dateDebut: { type: string }", 0)]
    [InlineData("startDateTime: { type: string }", 0)]
    [InlineData("start_datetime: { type: string }", 0)]
    [InlineData("eventTimestamp: { type: string }", 0)]
    [InlineData("createdAt: { type: string, format: date-time }, updatedAt: { type: string }", 2)]
    [InlineData("createdAt: { type: integer }", null)]
    [InlineData("createdAt: { type: integer, format: date }", null)]
    [InlineData("at: { type: string }", null)]
    [InlineData("time: { type: string }", null)]
    [InlineData("update: { type: string }", null)]
    [InlineData("candidate: { type: string }", null)]
    [InlineData("seat: { type: string }", null)]
    [InlineData("dateFormat: { type: string }", null)]
    [InlineData("date_range: { type: string }", null)]
    [InlineData("dateTimeZone: { type: string }", null)]
    [InlineData("up_to_date: { type: string }", null)]
    [InlineData("validToDate: { type: string }", 0)]
    [InlineData("the_date_used: { type: string }", null)]
    [InlineData("sortDate: { type: string, enum: [asc, desc] }", null)]
    [InlineData("updatedAt: { type: string, oneOf: [{ format: date }, { format: date-time }] }", null)]
    [InlineData("createdAt: { type: [string, 'null'] }", 0)]
    [InlineData("email: { type: string, format: email }", null)]
    [InlineData("'1': { type: string }", null)]
    public void The_dates_tell_how_they_are_written_or_not(string properties, int? earned) => Assert.Equal(
        earned is { } points ? new Points(points, 5) : null,
        PointsOf("written-dates", components: $"schemas: {{ Claim: {{ type: object, properties: {{ {properties} }} }} }}"));

    [Theory]
    [InlineData("cursor", "page_token", true)]
    [InlineData("offset", "$skip", true)]
    [InlineData("page", "pageNumber", true)]
    [InlineData("cursor", "page", false)]
    [InlineData("offset", "page", false)]
    [InlineData("cursor", "offset", false)]
    [InlineData("cursor", "limit", null)]
    [InlineData("pageSize", "limit", null)]
    [InlineData("page", "colour", null)]
    public void The_lists_are_paged_the_same_way_or_not(string first, string second, bool? alike) => Assert.Equal(
        alike is { } same ? new Points(same ? 2 : 0, 2) : null,
        PointsOf("one-way-to-page", $"{Listing(first)} }}, /rates: {{ {Listing(second)}"));

    // It may be read as the others are, whatever else it offers.
    [Fact]
    public void A_list_paged_in_two_ways_follows_the_others() =>
        Assert.True(Gives("one-way-to-page", $"{Listing("page")} }}, /rates: {{ {Listing("cursor", "page")}"));

    [Theory]
    [InlineData("deprecated: true, responses: { '200': {} }", true)]
    [InlineData("responses: { '200': { content: { application/pdf: {} } } }", true)]
    [InlineData("responses: { '200': { content: { application/pdf: {}, application/json: {} } } }", false)]
    [InlineData("responses: { '200': {} }", false)]
    public void What_will_stop_or_answers_a_file_is_not_compared(string other, bool alike) => Assert.Equal(alike, Gives(
        "one-way-to-page",
        $"{Listing("page")} }}, /rates: {{ {Listing("page")} }}, /old: {{ get: {{ parameters: [{{ name: cursor, in: query }}], {other} }}"));

    [Fact]
    public void Only_what_reads_is_paged() =>
        Assert.Null(PointsOf("one-way-to-page", $"{Listing("page")}, {Listing("cursor").Replace("get:", "post:", StringComparison.Ordinal)}"));

    // The names of the headers follow HTTP: they never spoil those of the contract.
    [Fact]
    public void The_name_of_a_header_does_not_count() => Assert.True(Gives(
        "consistent-names",
        "get: { parameters: [{ name: X-Trace-Id, in: header }, { name: session_id, in: cookie }, { name: claimId, in: query }], responses: { '204': {} } }"));

    [Theory]
    [InlineData("get: { summary: Read, description: Read the quotes of the day., responses: { '204': {} } }", true)]
    [InlineData("get: { summary: Read, responses: { '204': {} } }", false)]
    [InlineData("get: { description: Read, responses: { '204': {} } }", false)]
    [InlineData("get: { summary: Read, description: ' read ', responses: { '204': {} } }", false)]
    [InlineData("get: { summary: ' ', description: Read, responses: { '204': {} } }", false)]
    public void An_operation_has_a_summary_and_a_description_that_says_more_or_not(string path, bool given) => Assert.Equal(given, Gives("explained-operations", path));

    [Theory]
    [InlineData("3.0.3", false)]
    [InlineData("3.1.0", true)]
    [InlineData("3.1.1", true)]
    [InlineData("3.2.0", true)]
    public void The_schemas_are_those_of_JSON_Schema_or_not(string version, bool given) => Assert.Equal(given, Gives("standard-schemas", version: version));

    [Theory]
    [InlineData("post: { responses: { '201': {}, '409': {} } }", true)]
    [InlineData("post: { responses: { '201': {}, '4XX': {} } }", true)]
    [InlineData("post: { responses: { '201': {}, '400': {} } }", false)]
    public void A_creation_tells_what_it_answers_to_a_duplicate_or_not(string path, bool given) => Assert.Equal(given, Gives("declared-duplicates", path));

    [Theory]
    [InlineData("/quotes/{quoteId}", "delete", true)]
    [InlineData("/quotes/{quoteId}/", "delete", true)]
    [InlineData("/quotes/{quoteId}/cancel", "post", true)]
    [InlineData("/quotes/{quoteId}/Refunds", "post", true)]
    [InlineData("/quotes/{quoteId}/annulation", "put", true)]
    [InlineData("/quotes/{quoteId}", "get", false)]
    [InlineData("/quotes/{quoteId}", "patch", false)]
    [InlineData("/quotes/{quoteId}/cancel", "get", false)]
    [InlineData("/quotes/{quoteId}/cancellation-policy", "put", false)]
    [InlineData("/quotes/{quoteId}/lines/{lineId}", "delete", false)]
    [InlineData("/quotes/cancel", "post", false)]
    [InlineData("/policies/{policyId}/cancel", "post", false)]
    public void What_is_created_can_be_taken_back_or_not(string path, string method, bool given) => Assert.Equal(
        given,
        Gives("reversible-actions", $"post: {{ responses: {{ '201': {{}} }} }} }}, '{path}': {{ {method}: {{ responses: {{ '204': {{}} }} }}"));

    [Theory]
    [InlineData("standard-schemas", "get: { responses: { '204': {} } }", true)]
    [InlineData("explained-operations", "get: { responses: { '204': {} } }", true)]
    [InlineData("declared-duplicates", "post: { responses: { '200': {} } }", false)]
    [InlineData("reversible-actions", "post: { responses: { '200': {} } }", false)]
    [InlineData("declared-duplicates", "post: { responses: { '202': {} } }", false)]
    [InlineData("reversible-actions", "post: { responses: { '202': {} } }", false)]
    [InlineData("linked-operations", "post: { responses: { '202': {} } }", false)]
    [InlineData("idempotent-creations", "post: { responses: { '202': {} } }", true)]
    [InlineData("linked-operations", "get: { responses: { '200': {} } }", false)]
    [InlineData("linked-operations", "post: { responses: { '201': {} } }", true)]
    [InlineData("retry-delay", "get: { responses: { '200': {}, '500': {} } }", false)]
    [InlineData("retry-delay", "get: { responses: { '200': {}, '503': {} } }", true)]
    [InlineData("call-pace", "get: { responses: { '200': {}, '503': {} } }", false)]
    [InlineData("call-pace", "get: { responses: { '200': {}, '429': {} } }", true)]
    [InlineData("protected-changes", "post: { responses: { '201': {} } }, delete: { responses: { '204': {} } }", false)]
    [InlineData("protected-changes", "patch: { responses: { '200': {} } }", true)]
    [InlineData("dry-run", "get: { responses: { '200': {} } }", false)]
    [InlineData("dry-run", "delete: { responses: { '204': {} } }", true)]
    [InlineData("events", "get: { responses: { '200': {} } }", false)]
    [InlineData("events", "post: { responses: { '202': {} } }", true)]
    [InlineData("contact", "get: { responses: { '200': {} } }", true)]
    [InlineData("guide", "get: { responses: { '200': {} } }", true)]
    [InlineData("terms-of-use", "get: { responses: { '200': {} } }", true)]
    public void A_criterion_is_judged_only_where_it_applies(string criterion, string path, bool judged) => Assert.Equal(judged, PointsOf(criterion, path) is not null);

    [Theory]
    [InlineData("oauth: { type: oauth2, flows: { clientCredentials: { tokenUrl: 'https://a.test', scopes: {} } } }", true)]
    [InlineData("key: { type: apiKey, in: header, name: X-Key }", false)]
    public void Acting_for_a_person_is_judged_only_with_OAuth(string scheme, bool judged) =>
        Assert.Equal(judged, PointsOf("acting-for-a-person", components: $"securitySchemes: {{ {scheme} }}") is not null);

    // A refund is a creation too, that takes the first one back.
    [Theory]
    [InlineData("'201'")]
    [InlineData("'202'")]
    public void What_takes_back_is_not_to_be_taken_back(string answer) => Assert.True(
        Gives("reversible-actions", $"post: {{ responses: {{ '201': {{}} }} }} }}, '/quotes/{{quoteId}}/refunds': {{ post: {{ responses: {{ {answer}: {{}} }} }}"));

    // The guard writes a contract with anchors again before it is read: its version stays the one it declares.
    [Theory]
    [InlineData("3.0.3", false)]
    [InlineData("3.1.0", true)]
    public void The_version_of_a_contract_with_anchors_is_the_one_it_declares(string version, bool given) =>
        Assert.Equal(given, Gives("standard-schemas", document: "x-shared: &shared { a: 1 }\nx-again: *shared", version: version));

    // Each operation that asks to wait must tell how long, on every answer that asks it.
    [Fact]
    public void Only_the_operations_that_ask_to_wait_and_tell_how_long_count() => Assert.Equal(
        new Points(1, 5),
        PointsOf("retry-delay", """
            get: { responses: { '429': { headers: { Retry-After: {} } }, '503': { headers: { Retry-After: {} } } } },
            put: { responses: { '429': { headers: { Retry-After: {} } }, '503': {} } }, delete: { responses: { '503': {} } }, post: { responses: { '200': {} } }
            """.ReplaceLineEndings(" ")));

    private static string Listing(params string[] parameters) =>
        $"get: {{ parameters: [{string.Join(", ", parameters.Select(name => $"{{ name: {name}, in: query }}"))}], responses: {{ '200': {{}} }} }}";

    private static bool Gives(string criterion, string path = "get: { responses: { '204': {} } }", string document = "tags: []", string info = "description: Quotes", string components = "schemas: {}", string version = "3.1.0")
    {
        return PointsOf(criterion, path, document, info, components, version) is { } points && points.Earned == points.Possible;
    }

    /// <summary>The points on this criterion, for the agents or else for the humans; none when it has nothing to judge.</summary>
    private static Points? PointsOf(string criterion, string path = "get: { responses: { '204': {} } }", string document = "tags: []", string info = "description: Quotes", string components = "schemas: {}", string version = "3.1.0")
    {
        var score = Score(path, document, info, components, version);
        return score.Agents.Criteria.Concat(score.Humans.Criteria).FirstOrDefault(points => points.Criterion == criterion)?.Points;
    }

    private static ContractScore Score(string path = "get: { responses: { '204': {} } }", string document = "tags: []", string info = "description: Quotes", string components = "schemas: {}", string version = "3.1.0")
    {
        var contract = new OpenApiContractReadings(new ContractExpectationsReads(ContractAuditsModule.Outlines())).Read($$"""
            openapi: {{version}}
            info: { title: Quotes, version: "1", {{info}} }
            {{document}}
            paths: { /quotes: { {{path}} } }
            components: { {{components}} }
            """, TestContext.Current.CancellationToken);
        return ScoringGrid.Score(Assert.IsType<ContractToScore>(contract));
    }
}
