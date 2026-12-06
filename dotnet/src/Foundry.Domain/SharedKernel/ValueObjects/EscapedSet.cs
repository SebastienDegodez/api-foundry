namespace Foundry.Domain.SharedKernel;

/// <summary>What <c>\d</c>, <c>\W</c>, <c>\p{Alpha}</c>, <c>\P{L}</c>... stand for: a set, taken or left out.</summary>
internal sealed record EscapedSet(CodeUnitSet Set, bool Negated)
{
    /// <summary>The units the escape matches.</summary>
    internal CodeUnitSet Members() => Negated ? Set.Complement() : Set;

    /// <summary>The escape as a .NET pattern on its own.</summary>
    internal string Written() => Set.Class(Negated);
}
