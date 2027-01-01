namespace Foundry.Domain.Catalogue;

/// <summary>Lines that follow one another, the first and the last included, counted from 1.</summary>
public sealed record LineSpan(int From, int To);
