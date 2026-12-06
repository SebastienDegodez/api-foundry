namespace Foundry.Domain.Design;

/// <summary>
/// Why a technique could not cover a field: nothing to vary, or no declared validation error response for its invalid
/// values (E1.2).
/// </summary>
public enum GapReason
{
    NoConstraint,
    NoErrorResponse,
}

/// <summary>The written form of a <see cref="GapReason"/>.</summary>
public static class GapReasonExtensions
{
    /// <summary>The reason as written: <c>no-error-response</c>.</summary>
    public static string Text(this GapReason reason) => reason == GapReason.NoConstraint ? "no-constraint" : "no-error-response";
}
