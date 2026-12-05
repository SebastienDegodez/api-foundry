namespace Foundry.Domain.Design;

/// <summary>
/// The draws one generated value is made of, in the order a generator asks for them. Where they come from is hidden
/// behind the <see cref="IDrawSource"/> port: the same <see cref="DrawKey"/> gives the same draws (§11 Reproductibilité).
/// </summary>
public interface IDraws
{
    /// <summary>A whole number from zero to the bound excluded, every one as likely; the bound is positive.</summary>
    int Below(int bound);

    /// <summary>Sixty-four drawn bits, as a number.</summary>
    long AnyLong();

    /// <summary>One of the choices, every one as likely; the choices are not empty.</summary>
    T OneOf<T>(IReadOnlyList<T> choices) => choices[Below(choices.Count)];
}
