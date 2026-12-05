namespace Foundry.Domain.Design;

/// <summary>A named example of an operation (Microcks pairs its request and its response by this name) and its scalar values.</summary>
public sealed record NamedExample(string Name, ExampleScalars Scalars);
