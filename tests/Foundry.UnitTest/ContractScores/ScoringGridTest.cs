using Foundry.Domain.ContractScores;
using Foundry.Domain.ContractScores.Contract;
using Foundry.Domain.ContractScores.Grid;

namespace Foundry.UnitTest.ContractScores;

/// <summary>What the scenarios of the score do not tell: each rule of the grid alone, on what a contract declares.</summary>
public sealed class ScoringGridTest
{
    private const string Precise = "permitted-values";

    // A field tells its permitted values, or it does not: the frontier of the rule, keyword by keyword.
    [Theory]
    [InlineData("integer", "", true)]
    [InlineData("number", "", true)]
    [InlineData("boolean", "", true)]
    [InlineData("string", "", false)]
    [InlineData("string", "format", true)]
    [InlineData("string", "pattern", true)]
    [InlineData("string", "maxLength", true)]
    [InlineData("string", "enum", true)]
    [InlineData("string", "const", true)]
    [InlineData("string", "properties", false)]
    [InlineData("object", "", false)]
    [InlineData("object", "properties", true)]
    [InlineData("object", "additionalProperties", true)]
    [InlineData(null, "", false)]
    [InlineData(null, "allOf", true)]
    [InlineData(null, "anyOf", true)]
    [InlineData(null, "oneOf", true)]
    [InlineData("array", "", false)]
    public void A_schema_tells_the_permitted_values_or_not(string? type, string keyword, bool precise) =>
        Assert.Equal(precise ? 15 : 0, Earned(Precise, Fields(Schema(type, keyword))));

    [Fact]
    public void A_list_tells_the_permitted_values_its_items_tell()
    {
        var lists = Fields(new FieldSchema(Keywords("array", ""), Schema("integer", "")), new FieldSchema(Keywords("array", ""), Schema("string", "")));

        Assert.Equal(7, Earned(Precise, lists));
    }

    [Fact]
    public void A_content_without_schema_counts_as_a_field_that_tells_nothing()
    {
        var contract = Contract(new ContractFields([new ContractField(new(new("size", new("Quote", "size")), true), Schema("integer", ""))], [new("GET /quotes", "200")]), [new ContractContent(new("GET /quotes", "200"), false), new ContractContent(new("GET /quotes", "200"), false)]);

        Assert.Equal(7, Earned(Precise, contract));
    }

    [Fact]
    public void Two_operations_told_with_the_same_words_are_not_told_apart()
    {
        var contract = Worded(new(new("GET /quotes"), new(new("readA", false), new("Read a claim.", null))), new(new("GET /quotes"), new(new("readB", false), new("read  a CLAIM", null))), new(new("GET /quotes"), new(new("close", false), new("Close a claim", null))), new(new("GET /quotes"), new(new("other", false), new(" - ", null))));

        Assert.Equal((2, 5), (Earned("described-operations", contract), Earned("unique-identifiers", contract)));
    }

    [Fact]
    public void Two_operations_of_the_same_identifier_or_of_none_are_not_identified()
    {
        var contract = Worded(new(new("GET /quotes"), new(new("read", false), new("Read", null))), new(new("GET /quotes"), new(new(" read ", false), new("Close", null))), new(new("GET /quotes"), new(new(null, false), new("Open", null))), new(new("GET /quotes"), new(new("", false), new("Send", null))), new(new("GET /quotes"), new(new("list", false), new("List", null))));

        Assert.Equal(1, Earned("unique-identifiers", contract));
    }

    [Fact]
    public void A_criterion_without_anything_to_judge_leaves_the_total()
    {
        var score = ScoringGrid.Score(Worded(new OperationWording(new("GET /quotes"), new(new("ping", false), new("Ping", null)))));

        Assert.Equal((new Points(15, 30), new Points(15, 38)), (score.Agents.Total(), score.Humans.Total()));
        Assert.Equal(["described-operations", "unique-identifiers", "complete-address", "standard-schemas", "explained-operations"], score.Agents.Criteria.Select(points => points.Criterion));
    }

    [Theory]
    [InlineData("What the API is for.", 10)]
    [InlineData(" ", 0)]
    [InlineData(null, 0)]
    public void An_API_is_presented_or_not(string? presentation, int points)
    {
        var contract = Declaring(new ContractWording(Presented(presentation), new OperationWordings([])), Use(new ContractFields([], []), []));

        Assert.Equal(new Points(points, 16), ScoringGrid.Score(contract).Humans.Total());
    }

    // For the humans, all is given here but some operations: 38 points, of which these operations earn their share of 20. Nine of
    // them earn enough for the best level, which asks for all.
    [Theory]
    [InlineData(2, ReadinessLevel.Basic)]
    [InlineData(3, ReadinessLevel.AlmostReady)]
    [InlineData(5, ReadinessLevel.AlmostReady)]
    [InlineData(6, ReadinessLevel.Ready)]
    [InlineData(9, ReadinessLevel.Ready)]
    [InlineData(10, ReadinessLevel.Best)]
    public void The_level_follows_the_share_of_the_points(int described, ReadinessLevel level)
    {
        var score = ScoringGrid.Score(Declaring(new ContractWording(new("Quotes", new HashSet<ContractExtra>(Enum.GetValues<ContractExtra>())), new OperationWordings(Operations(described))), Use(new ContractFields([], []), [])));

        Assert.Equal(level, score.Humans.Readiness.Level);
    }

    [Fact]
    public void A_contract_that_says_nothing_is_not_ready()
    {
        var score = ScoringGrid.Score(Worded());

        Assert.Equal((ReadinessLevel.NotReady, ReadinessLevel.NotReady), (score.Agents.Readiness.Level, score.Humans.Readiness.Level));
        Assert.Empty(score.Humans.Readiness.Limits);
    }

    // A version that was published keeps what it asked: these two came with the seventh.
    [Theory]
    [InlineData(6, false)]
    [InlineData(7, true)]
    public void The_dates_are_asked_since_the_seventh_version(int version, bool asked)
    {
        var dated = Contract(new ContractFields([new ContractField(new(new("createdAt", new("Quote", "createdAt")), true), Schema("string", "format"))], []), []);

        Assert.Equal(asked, ScoringGrid.Appraise(dated, version).Score.Humans.Criteria.Any(points => points.Criterion == "written-dates"));
    }

    [Fact]
    public void The_share_of_nothing_is_none() => Assert.Equal(0, Points.None.Percent());

    private static IReadOnlyList<OperationWording> Operations(int described) =>
        [.. Enumerable.Range(0, 10).Select(index => new OperationWording(new("GET /quotes"), new(new("op" + index, true), index < described ? new("Quote " + index, "The quote of the day " + index) : new(null, null))))];

    private static ContractPresentation Presented(string? purpose) => new(purpose, new HashSet<ContractExtra>());

    private static FieldSchema Schema(string? type, string keyword) => new(Keywords(type, keyword), null);

    private static SchemaKeywords Keywords(string? type, string keyword) => new(new SchemaType(type, null), new HashSet<string>(keyword.Length == 0 ? [] : [keyword]));

    private static ContractToScore Fields(params FieldSchema[] schemas) => Contract(new ContractFields([.. schemas.Select(schema => new ContractField(new(new("size", new("Quote", "size")), false), schema))], []), []);

    private static ContractToScore Worded(params OperationWording[] operations) =>
        Declaring(new ContractWording(Presented(null), new OperationWordings(operations)), Use(new ContractFields([], []), []));

    private static ContractToScore Contract(ContractFields fields, IReadOnlyList<ContractContent> contents) =>
        Declaring(new ContractWording(Presented(null), new OperationWordings([])), Use(fields, contents));

    private static ContractToScore Declaring(ContractWording wording, ContractUse use) => new(new DeclaredContract(wording, use), HasBrokenReference: false);

    private static ContractUse Use(ContractFields fields, IReadOnlyList<ContractContent> contents) =>
        new(new ContractExchanges(fields, new ContractContents(contents)), new ContractCalls(new ContractEntry(new ServerAddresses([]), new AccessSchemes([])), new CallableOperations([])));

    private static int Earned(string criterion, ContractToScore contract) =>
        ScoringGrid.Score(contract).Agents.Criteria.Single(points => points.Criterion == criterion).Points.Earned;
}
