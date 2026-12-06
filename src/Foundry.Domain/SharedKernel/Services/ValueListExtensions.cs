namespace Foundry.Domain.SharedKernel;

/// <summary>Builds a <see cref="ValueList{T}"/> from a query.</summary>
public static class ValueListExtensions
{
    public static ValueList<T> ToValueList<T>(this IEnumerable<T> items) => new(items);
}
