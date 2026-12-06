namespace Foundry.Domain.Design;

/// <summary>
/// What a schema defines besides the values it declares: its structure, a type and members, and the constraints on
/// its values.
/// </summary>
public sealed record SchemaDefinition(SchemaStructure Structure, SchemaConstraints Constraints);
