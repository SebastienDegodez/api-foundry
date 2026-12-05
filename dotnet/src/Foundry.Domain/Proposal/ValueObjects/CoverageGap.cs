using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// What the submitting context could not cover: where, the operation and the field (empty for the whole operation),
/// and why, the technique and algorithm that tried and the reason.
/// </summary>
public sealed record CoverageGap(GapLocation Location, GapCause Cause)
{
    public CoverageGap(OperationKey operation, string field, Provenance provenance, string reason)
        : this(new GapLocation(operation, field), new GapCause(provenance, reason))
    {
    }

    public OperationKey Operation()
    {
        return Location.Operation;
    }

    public string Field()
    {
        return Location.Field;
    }

    public Provenance Provenance()
    {
        return Cause.Provenance;
    }

    public string Reason()
    {
        return Cause.Reason;
    }
}
