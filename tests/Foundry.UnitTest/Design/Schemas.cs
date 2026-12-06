using System.Globalization;
using Foundry.Domain.Design;

namespace Foundry.UnitTest.Design;

/// <summary>Schemas of the design unit tests, in a few words each. Port of Schemas.java.</summary>
internal static class Schemas
{
    internal static SchemaSpecification Scalar(string? type) =>
        new(DeclaredValues.None(), new SchemaStructure(SchemaType.Of(type), SchemaMembers.None()));

    internal static SchemaSpecification WithExample(string type, string? format, string? exampleJson) =>
        new(
            new DeclaredValues(exampleJson is null ? null : new ExampleValue(exampleJson), EnumeratedValues.None()),
            new SchemaStructure(new SchemaType(type, format), SchemaMembers.None()));

    /// <summary>An enumeration that also declares the format email: the enumeration comes first.</summary>
    internal static SchemaSpecification Enumerated(string type, params string[] jsonValues) =>
        new(
            new DeclaredValues(null, new EnumeratedValues(jsonValues.Select(json => new ExampleValue(json)))),
            new SchemaStructure(new SchemaType(type, "email"), SchemaMembers.None()));

    internal static SchemaSpecification Bounded(string type, NumericBound? minimum, NumericBound? maximum) =>
        Constrained(type, new SchemaConstraints(new NumericRange(minimum, maximum), LengthRange.None(), null));

    internal static SchemaSpecification Lengths(int? minimum, int? maximum) =>
        Constrained("string", new SchemaConstraints(NumericRange.None(), new LengthRange(minimum, maximum), null));

    internal static SchemaSpecification Patterned(string pattern, string? exampleJson) =>
        new(
            new DeclaredValues(exampleJson is null ? null : new ExampleValue(exampleJson), EnumeratedValues.None()),
            new SchemaStructure(SchemaType.Of("string"), SchemaMembers.None()),
            new SchemaConstraints(NumericRange.None(), LengthRange.None(), pattern));

    internal static NumericBound Inclusive(string value) => new(decimal.Parse(value, NumberStyles.Float, CultureInfo.InvariantCulture), false);

    internal static NumericBound Exclusive(string value) => new(decimal.Parse(value, NumberStyles.Float, CultureInfo.InvariantCulture), true);

    /// <summary>An object of these properties, in this order: name, schema, name, schema…</summary>
    internal static SchemaSpecification Object(params object[] namesAndSchemas)
    {
        var properties = new OrderedDictionary<string, SchemaSpecification>();
        for (var index = 0; index < namesAndSchemas.Length; index += 2)
        {
            properties[(string)namesAndSchemas[index]] = (SchemaSpecification)namesAndSchemas[index + 1];
        }
        return new SchemaSpecification(
            DeclaredValues.None(),
            new SchemaStructure(SchemaType.Of("object"), new SchemaMembers(new Properties(properties, []), null)));
    }

    internal static SchemaSpecification Array(SchemaSpecification items) =>
        new(DeclaredValues.None(), new SchemaStructure(SchemaType.Of("array"), new SchemaMembers(Properties.None(), items)));

    private static SchemaSpecification Constrained(string type, SchemaConstraints constraints) =>
        new(DeclaredValues.None(), new SchemaStructure(SchemaType.Of(type), SchemaMembers.None()), constraints);
}
