namespace Foundry.Domain.Design;

/// <summary>A constraint of a schema a negative example violates (E1.17).</summary>
public enum Constraint
{
    Type,
    Format,
    Pattern,
    Required,
}

/// <summary>The written form of a <see cref="Constraint"/>.</summary>
public static class ConstraintExtensions
{
    /// <summary>The constraint as the example's name writes it: <c>format</c>.</summary>
    public static string Text(this Constraint constraint) => constraint.ToString().ToLowerInvariant();
}
