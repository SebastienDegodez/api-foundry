using System.Collections;
using System.Runtime.CompilerServices;

namespace Foundry.Domain.SharedKernel;

/// <summary>
/// An immutable list that compares by its items, in order, as a Java <c>List</c> does: a C# record holding one is equal to
/// another holding the same items. Built by a collection expression (<c>[.. items]</c>). Shared kernel.
/// </summary>
[CollectionBuilder(typeof(ValueLists), nameof(ValueLists.Create))]
public sealed class ValueList<T> : IReadOnlyList<T>, IEquatable<ValueList<T>>
{
    private readonly T[] items;

    public ValueList(IEnumerable<T> items)
    {
        this.items = [.. items];
    }

    public int Count => items.Length;

    public T this[int index] => items[index];

    public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)items).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => items.GetEnumerator();

    public bool Equals(ValueList<T>? other) => other is not null && items.SequenceEqual(other.items);

    public override bool Equals(object? obj) => Equals(obj as ValueList<T>);

    /// <summary>As Java's <c>List.toString</c>: <c>[a, b]</c>.</summary>
    public override string ToString() => "[" + string.Join(", ", items) + "]";

    public override int GetHashCode() => items.Aggregate(0, HashCode.Combine);
}

/// <summary>The builder the compiler calls for a collection expression of a <see cref="ValueList{T}"/>.</summary>
public static class ValueLists
{
    public static ValueList<T> Create<T>(ReadOnlySpan<T> items) => new(items.ToArray());
}
