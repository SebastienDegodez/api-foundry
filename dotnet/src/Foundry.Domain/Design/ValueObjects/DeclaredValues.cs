namespace Foundry.Domain.Design;

/// <summary>The values a schema declares: its example and its enumeration.</summary>
public sealed record DeclaredValues(ExampleValue? Example, EnumeratedValues Enumeration)
{
    public static DeclaredValues None() => new(null, EnumeratedValues.None());

    internal ExampleValue? First() => Example ?? Enumeration.First();

    /// <summary>Whether the contract declares this value, as example or enumerated.</summary>
    internal bool Contains(ExampleValue value) => value.Equals(Example) || Enumeration.Contains(value);
}
