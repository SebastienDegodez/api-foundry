namespace Foundry.Domain.Design;

/// <summary>
/// Why a technique could not cover a field: nothing to vary, or no declared validation error response for its invalid
/// values (E1.2).
/// </summary>
public sealed record GapReason
{
    private GapReason(string text) => Text = text;

    public static GapReason NoConstraint { get; } = new("no-constraint");

    public static GapReason NoErrorResponse { get; } = new("no-error-response");

    public string Text { get; }
}
