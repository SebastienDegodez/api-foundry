using System.Globalization;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>The values a schema enumerates, in contract order.</summary>
public sealed class EnumeratedValues
{
    private const string OutsidePrefix = "X";

    private readonly ValueList<ExampleValue> values;

    public EnumeratedValues(IEnumerable<ExampleValue> values)
    {
        this.values = [.. values];
    }

    public static EnumeratedValues None() => new([]);

    /// <summary>Its first values, in contract order, at most that many.</summary>
    internal IReadOnlyList<ExampleValue> First(int count) => [.. values.Take(count)];

    internal bool Contains(ExampleValue value) => values.Contains(value);

    /// <summary>
    /// The enumerated value an observed one is: the same JSON, or the same number (<c>1.0</c> is <c>1</c>), each
    /// read safely (E2.16); none when it is outside the enumeration.
    /// </summary>
    internal ExampleValue? Declared(ExampleValue value) =>
        values.Contains(value)
            ? value
            : ObservedNumber.Of(value) is { } number
                ? values.FirstOrDefault(candidate => ObservedNumber.Of(candidate) == number)
                : null;

    /// <summary>Whether the schema enumerates its values.</summary>
    internal bool Enumerates() => values.Count != 0;

    /// <summary>Whether the value is one of them; any value when none is enumerated.</summary>
    internal bool Accepts(ExampleValue value) => values.Count == 0 || Contains(value);

    internal ExampleValue? First() => values.Count == 0 ? null : values[0];

    /// <summary>
    /// One representative of the valid partition, its middle value (S, M, L → M), and one value outside it when one
    /// can be told (S, M, L → XL); none for no enumeration.
    /// </summary>
    internal IReadOnlyList<DesignedValue> Partitions()
    {
        if (values.Count == 0)
        {
            return [];
        }
        var representative = DesignedValue.Of(values[values.Count / 2], true);
        return Outsider() is { } outsider ? [representative, DesignedValue.Of(outsider, false)] : [representative];
    }

    /// <summary>
    /// A text value: <c>X</c> before the last value until it is outside; a number: the largest plus one; nothing for
    /// any other enumeration.
    /// </summary>
    private ExampleValue? Outsider()
    {
        if (values.All(value => value.IsText()))
        {
            // Stryker disable once Linq : OutsideTexts() never ends, First never runs out
            return OutsideTexts().Select(ExampleValue.OfText).First(candidate => !values.Contains(candidate));
        }
        if (values.All(value => value.IsNumber()))
        {
            var largest = values.Select(value => value.Number()).OfType<decimal>().DefaultIfEmpty().Max();
            return new ExampleValue((largest + 1).ToString(CultureInfo.InvariantCulture));
        }
        return null;
    }

    private IEnumerable<string> OutsideTexts()
    {
        var text = OutsidePrefix + values[^1].Text();
        while (true)
        {
            yield return text;
            text = OutsidePrefix + text;
        }
    }
}
