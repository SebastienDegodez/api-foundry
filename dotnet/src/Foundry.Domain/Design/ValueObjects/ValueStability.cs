namespace Foundry.Domain.Design;

/// <summary>
/// How a field's value went across the calls of one class (E2.14): equal to its first value on every call, changed
/// within one <see cref="DynamicForm"/> of the table, or changed otherwise.
/// </summary>
internal enum ValueStability
{
    Stable,
    Unstable,
    Mixed,
}

/// <summary>How a <see cref="ValueStability"/> goes on.</summary>
internal static class ValueStabilityExtensions
{
    /// <summary>The stability once a call of the class gave the field <c>value</c>.</summary>
    internal static ValueStability After(this ValueStability stability, ExampleValue first, ExampleValue value)
    {
        if (stability == ValueStability.Mixed || first.Equals(value))
        {
            return stability;
        }

        return DynamicForm.Of(first).Holds(value) ? ValueStability.Unstable : ValueStability.Mixed;
    }
}
