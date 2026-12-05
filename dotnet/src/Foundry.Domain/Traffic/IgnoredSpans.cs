namespace Foundry.Domain.Traffic;

/// <summary>How many spans of a reception were not HTTP server spans, ignored and counted in the reception report (E2.7).</summary>
public sealed record IgnoredSpans(int Count);
