namespace Foundry.Domain.Catalogue;

/// <summary>The request of an example of an operation, by the example: its operation and its name.</summary>
public sealed record RequestOfExample(ExampleOfOperation Example, ExampleRequest Request);
