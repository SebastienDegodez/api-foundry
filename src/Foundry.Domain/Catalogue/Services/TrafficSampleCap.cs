namespace Foundry.Domain.Catalogue;

/// <summary>
/// The samples a replay keeps of the equivalence classes of an operation (FR-302, Q3): at most <see cref="Most"/>, the
/// classes of the most calls first, ties by the content of their sample, never by the order the exchange log kept them
/// in; no randomness. Their names (<see cref="ReplayNames.OfSample"/>) never meet those of the verified examples written
/// beside them.
/// </summary>
public static class TrafficSampleCap
{
    /// <summary>The most samples an operation gets.</summary>
    public const int Most = 5;

    /// <summary>
    /// The positions, among <paramref name="classes"/> (the calls of each class), of the classes kept, in the order
    /// they are written: the most calls first, then by <paramref name="keys"/> (the content of each class's sample),
    /// ordinal; classes alike in both stay in their order (a stable sort).
    /// </summary>
    public static IReadOnlyList<int> Chosen(IReadOnlyList<long> classes, IReadOnlyList<string> keys) =>
        [.. Enumerable.Range(0, classes.Count)
            .OrderByDescending(position => classes[position])
            .ThenBy(position => keys[position], StringComparer.Ordinal)
            .Take(Most)];
}
