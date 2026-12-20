namespace Foundry.Application.ClientGeneration;

/// <summary>A package the generated client needs, as Kiota names it: its name and its version (<c>Microsoft.Kiota.Bundle</c>, <c>2.2.0</c>).</summary>
public sealed record ClientPackage(string Name, string Version);
