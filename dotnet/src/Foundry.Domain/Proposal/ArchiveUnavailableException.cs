namespace Foundry.Domain.Proposal;

/// <summary>Refusal of a download from a proposal that has no approved snapshot (P-I2).</summary>
public sealed class ArchiveUnavailableException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ArchiveUnavailable";
}
