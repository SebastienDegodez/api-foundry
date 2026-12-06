using System.Globalization;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The text a free string field gets when no rank of PRD §9 gives it one (« sans IA, la génération reste complète »,
/// ai-gap-filling.feature): a string that declares no example, enumeration, pattern or format and whose name the v1
/// table does not know still gets a fictitious text within its lengths, after the AI, like a number without maximum.
/// </summary>
public sealed class GuessedTextsTests
{
    private const int Seeds = 200;

    private static readonly OperationKey CreatePet = new("POST /pets");

    public static TheoryData<int?, int?> Lengths => new()
    {
        { null, null },
        { 2, 30 },
        { 1, 1 },
        { 0, 0 },
        { 40, null },
        { null, 3 },
        { 12, 12 },
    };

    [Fact]
    public void AFreeTextIsResolvedWithoutAiFromTheFieldName()
    {
        var resolved = Resolution(new Seed("4211")).Resolve(Field("name", Text()));

        Assert.NotNull(resolved);
        Assert.StartsWith("\"name-", resolved.Value.Json, StringComparison.Ordinal);
        Assert.Equal(new ValueOrigin(ValueRank.Generators, "generators.format v1"), resolved.Origin);
    }

    [Theory]
    [MemberData(nameof(Lengths))]
    public void AFreeTextKeepsWithinItsDeclaredLengths(int? minimum, int? maximum)
    {
        var schema = Text(new LengthRange(minimum, maximum));
        foreach (var seed in Enumerable.Range(0, Seeds).Select(SeedOf))
        {
            var resolved = Resolution(seed).Resolve(Field("label", schema));
            Assert.NotNull(resolved);
            Assert.True(schema.Constraints.Length.Admits(Unquoted(resolved.Value).Length), resolved.Value.Json);
        }
    }

    [Fact]
    public void AFreeTextIsTheSameForTheSameSeedAndOtherForAnother()
    {
        var first = Resolution(new Seed("4211")).Resolve(Field("name", Text()));
        var again = Resolution(new Seed("4211")).Resolve(Field("name", Text()));
        var other = Enumerable.Range(1, 20).Select(number => Resolution(SeedOf(number)).Resolve(Field("name", Text())));

        Assert.Equal(first, again);
        Assert.Contains(other, value => !Equals(value, first));
    }

    [Fact]
    public void AnAiTheTeamAllowsFillsAFreeTextBeforeTheGuess()
    {
        var answer = new ResolvedValue(new ExampleValue("\"Rex\""), new ValueOrigin(ValueRank.Ai, "copilot-cli"));

        var resolved = Resolution(new Seed("4211")).With(new Answering(answer)).Resolve(Field("name", Text()));

        Assert.Equal(answer, resolved);
    }

    [Fact]
    public void NoTextIsGuessedAgainstAPatternAFormatOrImpossibleLengths()
    {
        var resolution = Resolution(new Seed("4211"));
        var unreadablePattern = new SchemaSpecification(
            DeclaredValues.None(),
            new SchemaStructure(SchemaType.Of("string"), SchemaMembers.None()),
            new SchemaConstraints(NumericRange.None(), "(unclosed"));
        var binary = new SchemaSpecification(DeclaredValues.None(), new SchemaStructure(new SchemaType("string", "binary"), SchemaMembers.None()));

        Assert.Null(resolution.Resolve(Field("name", unreadablePattern)));
        Assert.Null(resolution.Resolve(Field("name", binary)));
        Assert.Null(resolution.Resolve(Field("name", Text(new LengthRange(5, 2)))));
        Assert.Null(resolution.Resolve(Field("name", Typed("boolean"))));
    }

    [Fact]
    public void ARequiredFreeTextIsInTheRequiredOnlyExample()
    {
        var pet = Object(new OrderedDictionary<string, SchemaSpecification> { ["name"] = Text(), ["nickname"] = Text() }, ["name"]);
        var requiredOnly = ValueResolution.Of(new Seed("4211"), ExamplesMode.RequiredOnly, ValueLanguage.French, new SeededDrawSource());
        var complete = ValueResolution.Of(new Seed("4211"), ExamplesMode.Complete, ValueLanguage.French, new SeededDrawSource());

        var minimal = new ValueComposer(requiredOnly, new ValueRecorder()).Resolve(Body(pet))!.Json;
        var full = new ValueComposer(complete, new ValueRecorder()).Resolve(Body(pet))!.Json;

        Assert.Matches("^\\{\"name\":\"name-[0-9]{4}\"\\}$", minimal);
        Assert.Matches("^\\{\"name\":\"name-[0-9]{4}\",\"nickname\":\"nickname-[0-9]{4}\"\\}$", full);
    }

    private static ValueResolution Resolution(Seed seed) =>
        ValueResolution.Of(seed, ExamplesMode.Complete, ValueLanguage.French, new SeededDrawSource());

    private static Seed SeedOf(int number) => new((4211 + number).ToString(CultureInfo.InvariantCulture));

    private static string Unquoted(ExampleValue value) => value.Json[1..^1];

    private static ValueField Field(string name, SchemaSpecification schema) =>
        new(CreatePet, ValuePath.RequestBody().Property(name), name, schema, null);

    private static ValueField Body(SchemaSpecification schema) => new(CreatePet, ValuePath.RequestBody(), "body", schema, null);

    private static SchemaSpecification Text() => Text(LengthRange.None());

    private static SchemaSpecification Text(LengthRange length) =>
        new(
            DeclaredValues.None(),
            new SchemaStructure(SchemaType.Of("string"), SchemaMembers.None()),
            new SchemaConstraints(NumericRange.None(), length, null));

    private static SchemaSpecification Typed(string type) =>
        new(DeclaredValues.None(), new SchemaStructure(SchemaType.Of(type), SchemaMembers.None()));

    private static SchemaSpecification Object(OrderedDictionary<string, SchemaSpecification> properties, IReadOnlyList<string> required) =>
        new(
            DeclaredValues.None(),
            new SchemaStructure(SchemaType.Of("object"), new SchemaMembers(new Properties(properties, required), null)));

    /// <summary>A rank 6 source that answers every field, as an AI the team space allows.</summary>
    private sealed class Answering(ResolvedValue answer) : IValueSource
    {
        public ValueRank Rank => ValueRank.Ai;

        public ResolvedValue? ValueOf(ValueField field) => answer;
    }
}
