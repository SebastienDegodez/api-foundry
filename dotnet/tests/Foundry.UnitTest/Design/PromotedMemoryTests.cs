using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// Rank 4 of PRD §9, the promoted memory of a team (E4.2): a file of <c>.foundry/memory/</c> targets the fields whose
/// path ends with its field, segment by segment, ignoring case; the first file holding a value of the field's type
/// answers, drawn with the team's seed, and is cited. Port of PromotedMemoryTest.java.
/// </summary>
public sealed class PromotedMemoryTests
{
    private static readonly string[] CustomerIds = ["\"CUS-10001\"", "\"CUS-20931\""];
    private static readonly Seed TeamSeed = new("4211");
    private static readonly OperationKey Create = new("POST /customers");
    private static readonly MemoryFile Customers = new("customers.yaml", "customer.id", ["CUS-10001", "CUS-20931"]);

    [Theory]
    [InlineData("request.body.customer.id")]
    [InlineData("response.body[0].customer.id")]
    [InlineData("request.body.order.Customer.ID")]
    [InlineData("request.parameters.customer.id")]
    [InlineData("response.body.items[3].customer.id")]
    public void AFileTargetsAFieldWhosePathEndsWithItsField(string path)
    {
        var value = Memory(Customers).ValueOf(Field(path, "string"))!;
        Assert.Equal(ValueOrigin.Memory("customers.yaml"), value.Origin);
        Assert.Contains(value.Value.Json, CustomerIds);
    }

    [Theory]
    [InlineData("request.body.id")]
    [InlineData("request.body.customer")]
    [InlineData("request.body.customer.identifier")]
    [InlineData("request.body.mycustomer.id")]
    [InlineData("request.body")]
    public void AFileDoesNotTargetAnotherField(string path)
    {
        Assert.Null(Memory(Customers).ValueOf(Field(path, "string")));
        Assert.Empty(Memory(Customers).AlternativesOf(Field(path, "string")));
    }

    [Fact]
    public void AFileWithoutFieldTargetsNothing()
    {
        var blank = new MemoryFile("blank.yaml", " . ", ["x"]);
        Assert.Null(Memory(blank).ValueOf(Field("request.body.id", "string")));
    }

    [Fact]
    public void TheEmptySegmentsOfAFileFieldAreIgnored()
    {
        var doubled = new MemoryFile("doubled.yaml", "customer..id", ["CUS-1"]);
        Assert.Equal(
            new ResolvedValue(new ExampleValue("\"CUS-1\""), ValueOrigin.Memory("doubled.yaml")),
            Memory(doubled).ValueOf(Field("request.body.customer.id", "string")));
    }

    // Each file draws apart, keyed by its own source, as dictionaries do
    [Fact]
    public void TwoFilesOfTheSameValuesDrawApart()
    {
        var values = Enumerable.Range(0, 50).Select(index => "CUS-" + index).ToList();
        var customer = Field("request.body.customer.id", "string");
        var same = Enumerable.Range(0, 20)
            .Select(seed => new PromotedMemory(new Seed("s" + seed), [new MemoryFile("a.yaml", "customer.id", values)], new SeededDrawSource())
                .ValueOf(customer)!.Value
                .Equals(new PromotedMemory(new Seed("s" + seed), [new MemoryFile("b.yaml", "customer.id", values)], new SeededDrawSource())
                    .ValueOf(customer)!.Value))
            .ToHashSet();
        Assert.True(same.Contains(false), "the files a.yaml and b.yaml always drew the same value");
    }

    [Fact]
    public void TheFirstFileHoldingAValueOfTheTypeAnswers()
    {
        var words = new MemoryFile("a.yaml", "order.quantity", ["many"]);
        var numbers = new MemoryFile("b.yaml", "quantity", ["3"]);
        var value = Memory(words, numbers).ValueOf(Field("request.body.order.quantity", "integer"));
        Assert.Equal(new ResolvedValue(new ExampleValue("3"), ValueOrigin.Memory("b.yaml")), value);
    }

    [Fact]
    public void TheSameSeedDrawsTheSameValueAndTheAlternativesAreEveryValueOnce()
    {
        var customer = Field("request.body.customer.id", "string");
        Assert.Equal(Memory(Customers).ValueOf(customer), Memory(Customers).ValueOf(customer));
        Assert.Equal(
            new HashSet<string> { "\"CUS-10001\"", "\"CUS-20931\"" },
            Memory(Customers).AlternativesOf(customer).Select(value => value.Value.Json).ToHashSet());
        Assert.Equal(
            [ValueOrigin.Memory("customers.yaml"), ValueOrigin.Memory("customers.yaml")],
            Memory(Customers).AlternativesOf(customer).Select(value => value.Origin));
    }

    [Fact]
    public void ItAnswersAtRankFourCitingItsFile()
    {
        Assert.Equal(ValueRank.Memory, Memory(Customers).Rank);
        Assert.Equal(new ValueOrigin(ValueRank.Memory, "memory customers.yaml"), ValueOrigin.Memory("customers.yaml"));
    }

    [Fact]
    public void TheValuesOfAFileCanBeReadTwice()
    {
        var draws = new SeededDrawSource().DrawsFor(new DrawKey(TeamSeed, "twice"));
        var values = Customers.ValuesFor(Field("request.body.customer.id", "string"), draws);

        Assert.Equal(2, values.Count());
        Assert.Equal(2, values.Count());
        Assert.Equal(values.Select(value => value.Value.Json), values.Select(value => value.Value.Json));
    }

    private static PromotedMemory Memory(params MemoryFile[] files) => new(TeamSeed, files, new SeededDrawSource());

    private static ValueField Field(string path, string type)
    {
        var name = path[(path.LastIndexOf('.') + 1)..];
        return new ValueField(
            Create,
            new ValuePath(path),
            name,
            new SchemaSpecification(DeclaredValues.None(), new SchemaStructure(SchemaType.Of(type), SchemaMembers.None())),
            null);
    }
}
