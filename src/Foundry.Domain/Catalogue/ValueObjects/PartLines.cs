namespace Foundry.Domain.Catalogue;

/// <summary>Where a part stands in its contract: its lines, among all those of the contract.</summary>
public sealed record PartLines(LineSpan Span, int Total);
