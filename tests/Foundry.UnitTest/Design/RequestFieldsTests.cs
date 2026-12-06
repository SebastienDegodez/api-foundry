using Foundry.Domain.Design;

namespace Foundry.UnitTest.Design;

/// <summary>The scalar fields of a body a schema describes.</summary>
public sealed class RequestFieldsTests
{
    [Fact]
    public void ASchemaOfNoTypeHoldsNoBodyFieldEvenIfItListsProperties()
    {
        var properties = new OrderedDictionary<string, SchemaSpecification> { ["name"] = Schemas.Scalar("string") };
        var untyped = new SchemaSpecification(
            DeclaredValues.None(),
            new SchemaStructure(SchemaType.Of(null), new SchemaMembers(new Properties(properties), null)));

        Assert.Empty(untyped.BodyFields(FieldPath.Root()));
        Assert.Single(Schemas.Object("name", Schemas.Scalar("string")).BodyFields(FieldPath.Root()));
    }
}
