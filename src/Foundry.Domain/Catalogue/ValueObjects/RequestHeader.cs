namespace Foundry.Domain.Catalogue;

/// <summary>A header the request of an example declares, by its name, and its value.</summary>
public sealed record RequestHeader(string Name, string Value);
