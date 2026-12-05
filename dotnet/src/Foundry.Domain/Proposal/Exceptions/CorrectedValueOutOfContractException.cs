namespace Foundry.Domain.Proposal;

/// <summary>
/// Refusal of a correction whose value the schema of the contract refuses at its path (E5.5): nothing changes,
/// nothing is journaled.
/// </summary>
public sealed class CorrectedValueOutOfContractException(string path, ConformanceFindings findings) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "CorrectedValueOutOfContract";

    public string Path { get; } = path;

    public ConformanceFindings Findings { get; } = findings;
}
