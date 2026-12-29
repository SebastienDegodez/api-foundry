using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>A value a team declared in the card of its agent, whatever its form: the card says it, the form of the card is checked after.</summary>
public abstract record CardValue
{
    /// <summary>What is not declared, or is a value the card is never asked for: a number, a boolean, a null.</summary>
    public static readonly CardValue Other = new Unasked();

    /// <summary>The whole file, when it is not JSON, and the line where its reading stopped, the first being 1.</summary>
    public sealed record NotJson(long Line) : CardValue;

    public sealed record Text(string Written) : CardValue;

    public sealed record Items(ValueList<CardValue> Values) : CardValue;

    public sealed record Members(ValueList<CardMember> Fields) : CardValue;

    private sealed record Unasked : CardValue;
}

/// <summary>A field of an object of the card: its name and its value.</summary>
public sealed record CardMember(string Name, CardValue Value);
