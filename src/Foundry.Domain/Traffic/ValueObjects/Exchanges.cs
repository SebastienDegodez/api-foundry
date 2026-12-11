namespace Foundry.Domain.Traffic;

/// <summary>Exchanges, in the order they were received.</summary>
public sealed class Exchanges(IEnumerable<Exchange> exchanges)
{
    private readonly Exchange[] exchanges = [.. exchanges];

    public IEnumerable<Exchange> All => exchanges;

    public int Count => exchanges.Length;

    /// <summary>Each exchange, in the order it was received, told as the caller tells it.</summary>
    internal IEnumerable<T> Told<T>(Func<Exchange, T> told) => exchanges.Select(told);

    /// <summary>How many lack their response body (E2.3).</summary>
    public long IncompleteCount => exchanges.LongCount(exchange => !exchange.IsComplete);
}
