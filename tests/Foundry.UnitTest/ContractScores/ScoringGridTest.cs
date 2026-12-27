using Foundry.Domain.ContractScores;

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
        var contract = Contract(new ContractFields([new ContractField(true, Schema("integer", ""))], 1), [new ContractContent(false), new ContractContent(false)]);

        Assert.Equal(7, Earned(Precise, contract));
    }

    [Fact]
    public void Two_operations_told_with_the_same_words_are_not_told_apart()
    {
        var contract = Worded(new("readA", "Read a claim."), new("readB", "read  a CLAIM"), new("close", "Close a claim"), new("other", " - "));

        Assert.Equal((2, 5), (Earned("described-operations", contract), Earned("unique-identifiers", contract)));
    }

    [Fact]
    public void Two_operations_of_the_same_identifier_or_of_none_are_not_identified()
    {
        var contract = Worded(new("read", "Read"), new(" read ", "Close"), new(null, "Open"), new("", "Send"), new("list", "List"));

        Assert.Equal(1, Earned("unique-identifiers", contract));
    }

    [Fact]
    public void A_criterion_without_anything_to_judge_leaves_the_total()
    {
        var score = ScoringGrid.Score(Worded(new OperationWording("ping", "Ping")));

        Assert.Equal((new Points(15, 20), new Points(15, 25)), (score.Agents.Total(), score.Humans.Total()));
        Assert.Equal(["described-operations", "unique-identifiers", "complete-address"], score.Agents.Criteria.Select(points => points.Criterion));
    }

    [Theory]
    [InlineData("What the API is for.", 10)]
    [InlineData(" ", 0)]
    [InlineData(null, 0)]
    public void An_API_is_presented_or_not(string? presentation, int points)
    {
        var contract = new ContractToScore(new ContractWording(presentation, new OperationWordings([])), Use(new ContractFields([]), []));

        Assert.Equal(new Points(points, 10), ScoringGrid.Score(contract).Humans.Total());
    }

    private static FieldSchema Schema(string? type, string keyword) => new(Keywords(type, keyword), null);

    private static SchemaKeywords Keywords(string? type, string keyword) => new(type, new HashSet<string>(keyword.Length == 0 ? [] : [keyword]));

    private static ContractToScore Fields(params FieldSchema[] schemas) => Contract(new ContractFields([.. schemas.Select(schema => new ContractField(false, schema))]), []);

    private static ContractToScore Worded(params OperationWording[] operations) =>
        new(new ContractWording(null, new OperationWordings(operations)), Use(new ContractFields([]), []));

    private static ContractToScore Contract(ContractFields fields, IReadOnlyList<ContractContent> contents) =>
        new(new ContractWording(null, new OperationWordings([])), Use(fields, contents));

    private static ContractUse Use(ContractFields fields, IReadOnlyList<ContractContent> contents) =>
        new(new ContractExchanges(fields, new ContractContents(contents)), new ContractCalls(new ContractEntry(new ServerAddresses([]), new AccessSchemes([])), new CallableOperations([])));

    private static int Earned(string criterion, ContractToScore contract) =>
        ScoringGrid.Score(contract).Agents.Criteria.Single(points => points.Criterion == criterion).Points.Earned;
}
