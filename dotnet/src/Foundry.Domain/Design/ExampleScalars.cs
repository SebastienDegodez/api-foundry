namespace Foundry.Domain.Design;

/// <summary>
/// The scalar values of a named example, as text: those of its request parameters by name (<c>orderId</c>), those of its
/// success body by JSON pointer (<c>/id</c>). Read to choose a coherent example, never written.
/// </summary>
public sealed record ExampleScalars
{
    private readonly OrderedDictionary<string, string> parameters;
    private readonly OrderedDictionary<string, string> body;

    public ExampleScalars(OrderedDictionary<string, string> parameters, OrderedDictionary<string, string> body)
    {
        this.parameters = new OrderedDictionary<string, string>(parameters);
        this.body = new OrderedDictionary<string, string>(body);
    }

    public IReadOnlyDictionary<string, string> Parameters => parameters;

    public IReadOnlyDictionary<string, string> Body => body;

    /// <summary>As a Java <c>Map</c> compares: the same entries, in whatever order.</summary>
    public bool Equals(ExampleScalars? other) =>
        other is not null && SameEntries(parameters, other.parameters) && SameEntries(body, other.body);

    public override int GetHashCode() => HashCode.Combine(EntriesHash(parameters), EntriesHash(body));

    private static bool SameEntries(OrderedDictionary<string, string> first, OrderedDictionary<string, string> second) =>
        first.Count == second.Count && first.All(entry => second.TryGetValue(entry.Key, out var value) && value == entry.Value);

    private static int EntriesHash(OrderedDictionary<string, string> entries) =>
        entries.Aggregate(0, (sum, entry) => unchecked(sum + HashCode.Combine(entry.Key, entry.Value)));
}
