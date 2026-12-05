namespace Foundry.Domain.Traffic;

/// <summary>The report of one OTLP export: the exchanges it gave and the spans it ignored (E2.7).</summary>
public sealed record Reception(Exchanges Exchanges, IgnoredSpans Ignored);
