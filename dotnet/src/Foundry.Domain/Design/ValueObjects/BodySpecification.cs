namespace Foundry.Domain.Design;

/// <summary>A declared body: its optional schema and its declared examples.</summary>
public sealed record BodySpecification(SchemaSpecification? Schema, DeclaredExamples Examples)
{
    /// <summary>The value its schema resolves to, the first declared example enclosing it; that example alone without schema.</summary>
    internal ExampleValue? NominalValue(ExampleValues values) => values.ResponseBody(Schema, Examples.First());
}
