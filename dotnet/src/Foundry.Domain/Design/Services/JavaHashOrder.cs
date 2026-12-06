namespace Foundry.Domain.Design;

/// <summary>
/// The order in which a Java <c>HashMap</c> keyed by <c>Integer</c> hands its entries back, which a floating-point sum over
/// its values depends on: bucket by bucket, the buckets in index order, the entries of a bucket in the order they were put.
/// The table starts at 16 buckets and doubles when it holds more than three quarters of its size, or when one bucket
/// reaches nine entries in a table under 64 buckets. (Past 64 buckets Java turns a long bucket into a tree; its order is
/// not simulated.)
/// </summary>
internal sealed class JavaHashOrder
{
    private const int InitialCapacity = 16;
    private const int TreeifyLength = 9;
    private const int TreeifyCapacity = 64;

    private readonly List<int> keys = [];
    private int capacity = InitialCapacity;

    /// <summary>These distinct keys, put in this order, in the order the map iterates them.</summary>
    internal static IReadOnlyList<int> Of(IEnumerable<int> keysInPutOrder)
    {
        var table = new JavaHashOrder();
        foreach (var key in keysInPutOrder)
        {
            table.Put(key);
        }

        return [.. table.keys.Select((key, index) => (key, index)).OrderBy(entry => table.Bucket(entry.key)).ThenBy(entry => entry.index).Select(entry => entry.key)];
    }

    private int Bucket(int key) => key & (capacity - 1);

    private void Put(int key)
    {
        keys.Add(key);
        Treeify(key);
        Grow();
    }

    /// <summary>A bucket of nine entries in a small table makes it double instead of turning the bucket into a tree.</summary>
    private void Treeify(int key) =>
        capacity *= capacity < TreeifyCapacity && keys.Count(other => Bucket(other) == Bucket(key)) >= TreeifyLength ? 2 : 1;

    private void Grow() => capacity *= keys.Count > capacity * 3 / 4 ? 2 : 1;
}
