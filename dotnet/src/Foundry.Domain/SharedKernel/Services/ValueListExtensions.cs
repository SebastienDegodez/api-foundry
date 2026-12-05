namespace Foundry.Domain.SharedKernel;

/// <summary>Builds a <see cref="ValueList{T}"/> from a query, the way Java's <c>stream.toList()</c> ends one.</summary>
public static class ValueListExtensions
{
    public static ValueList<T> ToValueList<T>(this IEnumerable<T> items) => new(items);
}
