namespace Foundry.Domain.Catalogue;

/// <summary>
/// Refusal: a request of the operation needs the field (FR-602, Q2): without it, a partner could no longer call the operation.
/// The owner team masks the operation, or makes the field optional.
/// </summary>
public sealed class PartnerMaskRequiredFieldException : Exception
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PartnerMaskRequiredField";

    internal PartnerMaskRequiredFieldException(PartnerMask mask)
        : base(Reason)
    {
        Field = ((MaskedField)mask.Part).Field.Path;
        Operation = mask.OperationName;
    }

    /// <summary>The path of the field.</summary>
    public string Field { get; }

    /// <summary>The name of its operation.</summary>
    public string Operation { get; }
}
