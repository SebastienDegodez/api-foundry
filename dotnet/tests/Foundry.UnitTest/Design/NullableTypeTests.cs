using Foundry.Domain.Design;

namespace Foundry.UnitTest.Design;

/// <summary>
/// A type that admits <c>null</c> (<c>nullable: true</c> in OpenAPI 3.0, <c>type: [string, "null"]</c> in 3.1) puts an
/// observed <c>null</c> in its valid partition; a type that does not, outside it (E2.16). Port of NullableTypeTest.java.
/// </summary>
public sealed class NullableTypeTests
{
    private const string Pending = "needs SchemaSpecification, SchemaType and ExampleValue from EP-011-S01";

    [Theory(Skip = Pending)]
    [InlineData("string", true, "null", "valid")]
    [InlineData("string", false, "null", "outside")]
    [InlineData("integer", true, "null", "valid")]
    [InlineData("integer", false, "null", "outside")]
    [InlineData("integer", true, "\"7\"", "outside")]
    [InlineData("integer", true, "7", "valid")]
    [InlineData("string", true, "\"tarte\"", "valid")]
    public void ANullableTypeAdmitsNullAndStillRefusesAnotherType(string type, bool nullable, string json, string partition)
    {
        var schema = new SchemaSpecification(
            new DeclaredValues(null, new EnumeratedValues([])),
            new SchemaStructure(new SchemaType(new DeclaredType(type, nullable), null), SchemaMembers.None()));

        Assert.Equal(partition, FieldPartition.Of(schema, new ExampleValue(json)).Text);
    }
}
