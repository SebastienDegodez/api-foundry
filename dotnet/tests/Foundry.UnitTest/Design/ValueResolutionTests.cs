using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The last rank of PRD §9: the generators answer a field no earlier rank values. The contract and dictionary ranks are
/// proven by value-resolution.feature and dictionaries.feature. Port of ValueResolutionTest.java.
/// </summary>
public sealed class ValueResolutionTests
{
    private static readonly ValueResolution ContractAndGenerators =
        ValueResolution.Of(new Seed("4211"), ExamplesMode.Complete, ValueLanguage.French, new SeededDrawSource());

    [Fact]
    public void TheGeneratorsAnswerWhenNoEarlierRankDoes()
    {
        var origin = ContractAndGenerators.Resolve(Price(null))?.Origin;
        Assert.Equal(new ValueOrigin(ValueRank.Generators, "generators.format v1"), origin);
    }

    private static ValueField Price(string? example) =>
        Field(
            "price",
            new SchemaSpecification(
                new DeclaredValues(example is null ? null : new ExampleValue(example), EnumeratedValues.None()),
                new SchemaStructure(SchemaType.Of("number"), SchemaMembers.None())));

    private static ValueField Field(string name, SchemaSpecification schema) =>
        new(new OperationKey("GET /pastry/{name}"), ValuePath.ResponseBody().Property(name), name, schema, null);
}
