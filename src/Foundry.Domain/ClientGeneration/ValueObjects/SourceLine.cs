namespace Foundry.Domain.ClientGeneration;

/// <summary>A line of the consumer's code: its file, from the root of the repository, and its number (<c>src/Api.cs:118</c>) (FR-505).</summary>
public sealed record SourceLine(RepositoryPath File, int Number);
