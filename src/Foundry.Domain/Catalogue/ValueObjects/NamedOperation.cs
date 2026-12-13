namespace Foundry.Domain.Catalogue;

/// <summary>An operation a contract gives, by its verb and path, with its <c>operationId</c> when it gives one (FR-301).</summary>
public sealed record NamedOperation(string Key, string? Id);
