namespace Foundry.Domain.Catalogue;

/// <summary>Refusal: the contract in force of the API holds no such operation, field or example to mask from the partners (FR-602).</summary>
public sealed class PartnerMaskTargetUnknownException(MaskedPart part) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PartnerMaskTargetUnknown";

    /// <summary>The operation named.</summary>
    public string Operation { get; } = part.Operation.Value;
}
