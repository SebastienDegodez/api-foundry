namespace Foundry.Application.Design;

/// <summary>
/// The binary heap of <c>java.util.PriorityQueue</c> (sift up on offer, sift down on poll, iteration in array order):
/// .NET's <c>PriorityQueue</c> is a 4-ary heap, so among calls of the same time it would keep and list others than Java
/// did.
/// </summary>
internal sealed class JavaPriorityQueue<T>(IComparer<T> comparer)
{
    private readonly List<T> queue = [];

    public int Count => queue.Count;

    /// <summary>The items in the order of the heap array, as Java iterates it.</summary>
    public IReadOnlyList<T> Items => queue;

    public void Offer(T item)
    {
        queue.Add(item);
        SiftUp(queue.Count - 1, item);
    }

    /// <summary>Removes the least item.</summary>
    public void Poll()
    {
        var last = queue[^1];
        queue.RemoveAt(queue.Count - 1);
        if (queue.Count > 0)
        {
            SiftDown(0, last);
        }
    }

    private void SiftUp(int position, T item)
    {
        var index = position;
        while (index > 0)
        {
            var parent = (index - 1) >> 1;
            if (comparer.Compare(item, queue[parent]) >= 0)
            {
                break;
            }

            queue[index] = queue[parent];
            index = parent;
        }

        queue[index] = item;
    }

    private void SiftDown(int position, T item)
    {
        var index = position;
        var half = queue.Count >> 1;
        while (index < half)
        {
            var child = (index << 1) + 1;
            var right = child + 1;
            if (right < queue.Count && comparer.Compare(queue[child], queue[right]) > 0)
            {
                child = right;
            }

            if (comparer.Compare(item, queue[child]) <= 0)
            {
                break;
            }

            queue[index] = queue[child];
            index = child;
        }

        queue[index] = item;
    }
}
