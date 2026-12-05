namespace Foundry.Domain.Design;

/// <summary>
/// The constraint a negative example violates and the value that violates it; none (null) when the field is omitted
/// (<c>required</c>) (E1.17).
/// </summary>
public sealed record ViolatingValue(Constraint Constraint, ExampleValue? Value)
{
    /// <summary>The constraint as the example's name writes it.</summary>
    internal string ConstraintText() => Constraint.Text();
}
