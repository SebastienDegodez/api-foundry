using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// A field (empty for the whole operation) a technique could not cover, and why: where the gap is and what caused it.
/// </summary>
public sealed record CoverageGap(GapLocation Location, GapCause Cause)
{
    public CoverageGap(OperationKey operation, string field, ExampleLabel label, GapReason reason)
        : this(new GapLocation(operation, field), new GapCause(label, reason))
    {
    }

    public OperationKey Operation() => Location.Operation;

    /// <summary>The field's path, empty for the whole operation.</summary>
    public string Field() => Location.Field;

    public ExampleLabel Label() => Cause.Label;

    public GapReason Reason() => Cause.Reason;
}
