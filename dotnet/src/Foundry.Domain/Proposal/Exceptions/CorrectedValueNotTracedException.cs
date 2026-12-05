namespace Foundry.Domain.Proposal;

/// <summary>
/// Refusal of a correction whose path names no value the item traces (P-I8, E5.1): nothing changes, nothing is
/// journaled.
/// </summary>
public sealed class CorrectedValueNotTracedException(string path) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "CorrectedValueNotTraced";

    public string Path { get; } = path;
}
