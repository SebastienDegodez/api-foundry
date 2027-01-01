namespace Foundry.Domain.Catalogue;

/// <summary>What an agent asks of the text of a contract: the line to start at, or the word to go to; neither, its start.</summary>
public sealed record ExcerptAsked(int? From, string? Containing);
