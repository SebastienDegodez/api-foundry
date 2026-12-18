namespace Foundry.Domain.Catalogue;

/// <summary>The request of an example kept beside the operations of an API, as a migration guide may call it (FR-304).</summary>
public sealed record ExampleCall(ExampleOfOperation Example, CallRequest Request);
