namespace Foundry.Domain.Design;

/// <summary>
/// What the contract declares about a value field: its name with its schema, and the value an enclosing declared
/// example gives it, if any.
/// </summary>
public sealed record FieldDeclaration(NamedSchema Named, ExampleValue? Enclosing)
{
    internal string Name => Named.Name;

    internal SchemaSpecification Schema => Named.Schema;

    /// <summary>The declaration of an element of this array field, named like the array.</summary>
    internal FieldDeclaration Element(SchemaSpecification itemSchema, ExampleValue? declared) =>
        new(new NamedSchema(Name, itemSchema), declared);
}
