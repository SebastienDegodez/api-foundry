using System.Collections;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The contract in force of an API as its owner team may mask it (FR-602), first-class collection of its operations. It admits
/// a mask, and tells what became of one put on a former version.
/// </summary>
public sealed class MaskableContract : IEnumerable<MaskableOperation>
{
    private readonly IReadOnlyList<MaskableOperation> operations;

    private MaskableContract(IEnumerable<MaskableOperation> operations)
    {
        this.operations = [.. operations];
    }

    public static MaskableContract Of(IEnumerable<MaskableOperation> operations) => new(operations);

    /// <summary>
    /// The mask of this part: refused with <see cref="PartnerMaskTargetUnknownException"/> when the contract does not hold it,
    /// and with <see cref="PartnerMaskRequiredFieldException"/> when a request needs it: a partner could no longer call the
    /// operation, nor know why.
    /// </summary>
    public PartnerMask Admit(MaskedPart part)
    {
        var holder = operations.FirstOrDefault(operation => operation.Holds(part)) ?? throw new PartnerMaskTargetUnknownException(part);
        var mask = new PartnerMask(part, holder.Named.Id);
        return holder.Parts.Require(part) ? throw new PartnerMaskRequiredFieldException(mask) : mask;
    }

    /// <summary>What this mask does on the contract in force: it hides its part, hides nothing any longer, or hides a field a request now needs.</summary>
    public PartnerMaskStanding StandingOf(PartnerMask mask)
    {
        var part = mask.Part;
        var holder = operations.FirstOrDefault(operation => mask.Concerns(operation.Named) && operation.Holds(part with { Operation = operation.Named.Key }));
        return holder is null ? PartnerMaskStanding.Absent : holder.Parts.Require(part) ? PartnerMaskStanding.Required : PartnerMaskStanding.Hiding;
    }

    public IEnumerator<MaskableOperation> GetEnumerator() => operations.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>What a mask does on the contract in force (FR-602), told to the owner team alone.</summary>
public enum PartnerMaskStanding
{
    /// <summary>It hides its part.</summary>
    Hiding,

    /// <summary>The contract no longer holds its part: it hides nothing, and may be lifted.</summary>
    Absent,

    /// <summary>A new version of the contract requires the field in a request: it stays hidden, and a partner can no longer call the operation knowingly.</summary>
    Required,
}
