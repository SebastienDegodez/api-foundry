using Foundry.Domain.Design;

namespace Foundry.UnitTest.Design;

/// <summary>
/// Whether a schema accepts a value, as a response field reusing its request's value and a numbered path parameter ask
/// it (E1.8, PRD §5): its type, its enumeration, its range, its known format, its pattern and its length.
/// </summary>
public sealed class SchemaAcceptanceTests
{
    private static readonly Dictionary<string, (SchemaSpecification Schema, string Json, bool Accepted)> Cases = new()
    {
        ["a string refuses a number"] = (Schemas.Scalar("string"), "4", false),
        ["an untyped schema takes a number"] = (Schemas.Scalar(null), "4", true),
        ["an integer takes a whole number"] = (Schemas.Scalar("integer"), "4", true),
        ["an integer refuses a text"] = (Schemas.Scalar("integer"), "\"abc\"", false),
        ["an integer refuses a decimal"] = (Schemas.Scalar("integer"), "4.5", false),
        ["a number takes a decimal"] = (Schemas.Scalar("number"), "4.5", true),
        ["a boolean takes true"] = (Schemas.Scalar("boolean"), "true", true),
        ["a boolean refuses a text"] = (Schemas.Scalar("boolean"), "\"true\"", false),
        ["an object takes an object"] = (Schemas.Scalar("object"), "{}", true),
        ["a maximum refuses one more"] = (Schemas.Bounded("integer", Schemas.Inclusive("1"), Schemas.Inclusive("2")), "3", false),
        ["a minimum refuses one less"] = (Schemas.Bounded("integer", Schemas.Inclusive("1"), Schemas.Inclusive("2")), "0", false),
        ["an exclusive minimum refuses itself"] = (Schemas.Bounded("integer", Schemas.Exclusive("1"), null), "1", false),
        ["an enumeration refuses another value"] = (OnlyA(), "\"A-2\"", false),
        ["a uuid refuses a numbered uuid"] = (Formatted("uuid"), "\"3f6c2a9e-1b7d-4c2e-9a41-0d5b8e7f1c23-2\"", false),
        ["a date refuses a numbered date"] = (Formatted("date"), "\"2026-03-14-2\"", false),
        ["a date-time refuses a numbered one"] = (Formatted("date-time"), "\"2026-03-14T09:30:00Z-2\"", false),
        ["an email refuses a name"] = (Formatted("email"), "\"lea\"", false),
        ["a uri refuses a word"] = (Formatted("uri"), "\"orders\"", false),
        ["an ipv4 refuses a numbered one"] = (Formatted("ipv4"), "\"192.0.2.10-2\"", false),
        ["an ipv4 refuses a part above 255"] = (Formatted("ipv4"), "\"192.0.2.256\"", false),
        ["an unknown format judges nothing"] = (Formatted("color"), "\"blue\"", true),
        ["a pattern refuses a numbered match"] = (Schemas.Patterned("^ORD-[0-9]{3}$", null), "\"ORD-104-2\"", false),
        ["an unreadable pattern judges nothing"] = (Schemas.Patterned("[", null), "\"x\"", true),
        ["a length takes its minimum"] = (Schemas.Lengths(2, 3), "\"ab\"", true),
        ["a length takes its maximum"] = (Schemas.Lengths(2, 3), "\"abc\"", true),
        ["a length refuses one less"] = (Schemas.Lengths(2, 3), "\"a\"", false),
        ["a length refuses one more"] = (Schemas.Lengths(2, 3), "\"abcd\"", false),
        ["no length takes any text"] = (Schemas.Lengths(null, null), "\"\"", true),
    };

    private static readonly string[] Numbers = ["36", "37"];

    public static TheoryData<string> Values => [.. Cases.Keys];

    [Theory]
    [MemberData(nameof(Values))]
    public void AcceptsOnlyTheValuesItsSchemaAdmits(string rule)
    {
        var (schema, json, accepted) = Cases[rule];
        Assert.Equal(accepted, schema.Accepts(new ExampleValue(json)));
    }

    [Fact]
    public void AnEnumerationOfNumbersTakesItsNumber()
    {
        var sizes = new SchemaSpecification(
            new DeclaredValues(null, new EnumeratedValues([new ExampleValue("36")])),
            new SchemaStructure(SchemaType.Of("integer"), SchemaMembers.None()));
        Assert.Equal([true, false], Numbers.Select(json => sizes.Accepts(new ExampleValue(json))));
    }

    private static SchemaSpecification OnlyA() =>
        new(
            new DeclaredValues(null, new EnumeratedValues([new ExampleValue("\"A\"")])),
            new SchemaStructure(SchemaType.Of("string"), SchemaMembers.None()));

    private static SchemaSpecification Formatted(string format) => Schemas.WithExample("string", format, null);
}
