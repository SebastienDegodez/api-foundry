namespace Foundry.Domain.Traffic;

/// <summary>The report of one OTLP export: the exchanges it gave and the spans it ignored (E2.7).</summary>
public sealed record Reception(Exchanges Exchanges, IgnoredSpans Ignored)
{
    /// <summary>The exchanges it gave, in arrival order, each told as the caller tells it.</summary>
    internal IEnumerable<T> ExchangesTold<T>(Func<Exchange, T> told) => Exchanges.Told(told);
}
