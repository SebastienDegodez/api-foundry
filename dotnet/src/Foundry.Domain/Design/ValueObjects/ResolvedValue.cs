namespace Foundry.Domain.Design;

/// <summary>The value a source gives a field, and its origin.</summary>
public sealed record ResolvedValue(ExampleValue Value, ValueOrigin Origin);
