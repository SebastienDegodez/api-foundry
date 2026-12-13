namespace Foundry.Domain.Catalogue;

/// <summary>The person who reviewed an example, and when; undated for a journal line written before the instant was kept.</summary>
public sealed record ExampleReviewer(string Name, DateTimeOffset? At);
