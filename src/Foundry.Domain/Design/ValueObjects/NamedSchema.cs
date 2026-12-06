namespace Foundry.Domain.Design;

/// <summary>A field's name, and the schema its value follows.</summary>
public sealed record NamedSchema(string Name, SchemaSpecification Schema);
