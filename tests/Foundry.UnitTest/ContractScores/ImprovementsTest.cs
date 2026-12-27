using Foundry.Application.ContractAudits;
using Foundry.Domain.ContractScores;
using Foundry.Domain.ContractScores.Contract;
using Foundry.Domain.ContractScores.Grid;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.ContractScores;
using Foundry.Infrastructure.ContractScores.Contract;

namespace Foundry.UnitTest.ContractScores;

/// <summary>What the scenarios of the improvements do not tell: the points each brings alone, and where each thing lacks.</summary>
public sealed class ImprovementsTest
{
    private const string Contract = """
        openapi: 3.0.3
        info: { title: Quotes, version: "1" }
        servers: [{ url: 'http://quotes.example.test' }]
        paths:
          /quotes:
            parameters: [{ name: Trace-Id, in: header, schema: { type: string } }]
            get:
              parameters: [{ name: page_size, in: query, schema: { type: string } }]
              responses: { '200': { content: { application/json: {} } } }
            post:
              requestBody: { $ref: '#/components/requestBodies/Ask' }
              responses:
                '201': { $ref: '#/components/responses/Quote' }
                '400': { content: { application/problem+json: { schema: { type: object } } } }
          /quotes/{quoteId}:
            get:
              deprecated: true
              parameters: [{ $ref: '#/components/parameters/QuoteId' }]
              responses: { '202': { description: Later }, '400': { content: { text/plain: {} } } }
        components:
          parameters:
            QuoteId: { name: quoteId, in: path, required: true, schema: { type: string } }
          requestBodies:
            Ask: { content: { application/json: { schema: { type: object, properties: { product: { type: object, properties: { fullName: { type: string } } } } } } } }
          responses:
            Quote: { content: { application/json: { schema: { $ref: '#/components/schemas/Quote' } } } }
          schemas:
            Quote: { type: object, properties: { monthlyPrice: { type: number }, label: { type: string } } }
          securitySchemes:
            key: { type: apiKey, in: query, name: key }
        """;

    [Theory]
    [InlineData("permitted-values", 6, "QuoteId › quoteId", "Quote › label", "Ask › fullName", "/quotes › Trace-Id", "GET /quotes › page_size", "GET /quotes › 200")]
    [InlineData("conforming-examples", 5, "POST /quotes › requestBody", "GET /quotes › 200", "POST /quotes › 201", "POST /quotes › 400", "GET /quotes/{quoteId} › 400")]
    [InlineData("described-operations", 3, "GET /quotes", "POST /quotes", "GET /quotes/{quoteId}")]
    [InlineData("described-success", 1, "GET /quotes")]
    [InlineData("stable-errors", 2, "GET /quotes", "GET /quotes/{quoteId}")]
    [InlineData("idempotent-creations", 1, "POST /quotes")]
    [InlineData("followed-work", 1, "GET /quotes/{quoteId}")]
    [InlineData("announced-end", 1, "GET /quotes/{quoteId}")]
    [InlineData("safe-access", 1, "key")]
    [InlineData("explained-access", 1, "key")]
    [InlineData("encrypted-calls", 1, "http://quotes.example.test")]
    [InlineData("described-servers", 1, "http://quotes.example.test")]
    [InlineData("consistent-names", 1, "GET /quotes › page_size")]
    [InlineData("presentation", 1)]
    [InlineData("dry-run", 1)]
    public void An_improvement_tells_where_something_lacks(string criterion, int count, params string[] places)
    {
        var where = Improvements(Contract).Single(improvement => improvement.Lack.Criterion == criterion).Lack.Where;

        Assert.Equal(count, where.Count);
        Assert.Equal(places.Order(), where.First.Order());
    }

    // #1006 AC-01: an agent corrects them in one go; the count tells the rest.
    [Theory]
    [InlineData(12, 12)]
    [InlineData(60, 50)]
    public void An_improvement_gives_the_places_up_to_fifty_and_counts_them_all(int fields, int given)
    {
        var properties = string.Join("\n", Enumerable.Range(1, fields).Select(index => $"        field{index}: {{ type: string }}"));
        var contract = $"openapi: 3.0.3\ninfo: {{ title: Claims, version: '1' }}\npaths: {{}}\ncomponents:\n  schemas:\n    Claim:\n      type: object\n      properties:\n{properties}\n";

        var where = Improvements(contract).Single(improvement => improvement.Lack.Criterion == "described-fields").Lack.Where;

        Assert.Equal((fields, given), (where.Count, where.First.Count));
        Assert.Equal(("Claim › field1", $"Claim › field{given}"), (where.First[0], where.First[^1]));
    }

    [Fact]
    public void What_brings_the_most_comes_first_and_for_as_many_points_what_has_the_fewest_places()
    {
        var improvements = Improvements(Contract);

        var order = improvements.Select(improvement => (-(improvement.Gain.Agents + improvement.Gain.Humans), improvement.Lack.Where.Count)).ToList();
        Assert.Equal(order.Order(), order);
        Assert.DoesNotContain(improvements, improvement => improvement.Gain is { Agents: 0, Humans: 0 });
    }

    // Three points are left to the humans on the described operations: the two bonuses bring two, then one.
    [Fact]
    public void A_bonus_brings_no_more_than_what_is_left()
    {
        var operation = new OperationWording(new("GET /quotes"), new(new("read", true), "Read"));
        var others = Enumerable.Range(0, 14).Select(index => new OperationWording(new("GET /" + index), new(new("op" + index, true), "Read " + index)));
        var contract = Worded([.. others, operation with { Words = operation.Words with { Text = null } }]);

        var appraisal = ScoringGrid.Appraise(contract);
        var gains = appraisal.Improvements.ToDictionary(improvement => improvement.Lack.Criterion, improvement => improvement.Gain);

        Assert.Equal(new Points(25, 25), appraisal.Score.Humans.Total());
        Assert.DoesNotContain("contact", gains.Keys);
        Assert.Equal(new PointsToGain(1, 0), gains["described-operations"]);
        Assert.Equal(new PointsToGain(2, 0), gains["retry-delay"]);
    }

    [Theory]
    [InlineData("paged-lists")]
    [InlineData("dry-run")]
    [InlineData("protected-changes")]
    [InlineData("explained-access")]
    [InlineData("consistent-names")]
    public void Nothing_is_asked_of_an_API_without_what_it_is_about(string criterion)
    {
        const string bare = """
            openapi: 3.0.3
            info: { title: Quotes, version: "1" }
            paths: { /quotes: { get: { responses: { '204': { description: Nothing } } } } }
            """;

        Assert.DoesNotContain(Improvements(bare), improvement => improvement.Lack.Criterion == criterion);
    }

    // The bonuses fill the total: the key brings no point any more, and the best status still waits for it.
    [Fact]
    public void What_the_status_waits_for_stays_listed_even_without_a_point_to_gain()
    {
        var contract = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ContractScores", "reference", "quotes-api-1.0.yaml"))
            .Replace("Idempotency-Key", "X-Trace", StringComparison.Ordinal)
            .Replace("description: Why the call was refused", "description: Refused\n      headers: { Retry-After: {}, RateLimit: {} }\n      links: { next: { operationId: getQuote } }", StringComparison.Ordinal);

        var improvement = Assert.Single(Improvements(contract));

        Assert.Equal(("idempotent-creations", new PointsToGain(0, 0)), (improvement.Lack.Criterion, improvement.Gain));
        Assert.Equal(["POST /quotes"], improvement.Lack.Where.First);
    }

    [Fact]
    public void Two_contents_at_one_place_are_two_to_correct_and_one_place()
    {
        const string contract = """
            openapi: 3.0.3
            info: { title: Quotes, version: "1" }
            paths: { /quotes: { get: { responses: { '200': { content: { application/json: { schema: { type: object } }, application/xml: {} } } } } } }
            """;

        var where = Improvements(contract).Single(improvement => improvement.Lack.Criterion == "conforming-examples").Lack.Where;

        Assert.Equal(2, where.Count);
        Assert.Equal(["GET /quotes › 200"], where.First);
    }

    [Fact]
    public void A_contract_without_server_names_no_place()
    {
        const string contract = """
            openapi: 3.0.3
            info: { title: Quotes, version: "1" }
            paths: { /quotes: { get: { responses: { '204': { description: Nothing } } } } }
            """;

        Assert.Empty(Improvements(contract).Single(improvement => improvement.Lack.Criterion == "complete-address").Lack.Where.First);
    }

    // The place of a content is one for the response: a path is never copied for each media type of a shared response.
    [Fact]
    public void The_contents_of_a_shared_response_share_their_place()
    {
        var types = string.Join(", ", Enumerable.Range(0, 500).Select(index => $"application/v{index}+json: {{}}"));
        var contract = "openapi: 3.0.3\ninfo: { title: Quotes, version: '1' }\npaths: { /quotes: { get: { responses: { '200': { $ref: '#/components/responses/Many' } } } } }\n"
            + "components: { responses: { Many: { description: Many, content: { " + types + " } } } }";
        var read = Assert.IsType<ContractToScore>(new OpenApiContractReadings(new ContractExpectationsReads(ContractAuditsModule.Outlines())).Read(contract, TestContext.Current.CancellationToken));

        var contents = read.Declared.Use.Exchanges.Contents.All;

        Assert.Equal(500, contents.Count);
        Assert.Single(contents.Select(content => content.Place).Distinct(ReferenceEqualityComparer.Instance));
    }

    [Fact]
    public void A_shared_parameter_of_its_own_name_is_named_once()
    {
        const string contract = """
            openapi: 3.0.3
            info: { title: Quotes, version: "1" }
            paths: {}
            components: { parameters: { quoteId: { name: quoteId, in: query, schema: { type: string } } } }
            """;

        Assert.Equal(["quoteId"], Improvements(contract).Single(improvement => improvement.Lack.Criterion == "described-fields").Lack.Where.First);
    }

    [Fact]
    public void An_endless_name_is_cut()
    {
        var name = new string('a', 500);
        var field = new string('b', 500);
        var contract = $$"""
            openapi: 3.0.3
            info: { title: Quotes, version: "1" }
            paths: {}
            components: { schemas: { {{name}}: { type: object, properties: { {{field}}: { type: string } } } } }
            """;

        var place = Assert.Single(Improvements(contract).Single(improvement => improvement.Lack.Criterion == "described-fields").Lack.Where.First);

        Assert.Equal(new string('a', 120) + "… › " + new string('b', 120) + "…", place);
    }

    private static ContractToScore Worded(IReadOnlyList<OperationWording> operations) => new(
        new DeclaredContract(
            new ContractWording(new ContractPresentation("Quotes", new HashSet<ContractExtra>()), new OperationWordings(operations)),
            new ContractUse(
                new ContractExchanges(new ContractFields([], []), new ContractContents([])),
                new ContractCalls(new ContractEntry(new ServerAddresses([]), new AccessSchemes([])), new CallableOperations([])))),
        HasBrokenReference: false);

    private static IReadOnlyList<Improvement> Improvements(string contract) => ScoringGrid.Appraise(Assert.IsType<ContractToScore>(
        new OpenApiContractReadings(new ContractExpectationsReads(ContractAuditsModule.Outlines())).Read(contract, TestContext.Current.CancellationToken))).Improvements;
}
