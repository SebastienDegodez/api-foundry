using Foundry.Application.Design.Published;

namespace Foundry.Application.ContractAudits;

/// <summary>
/// Stands in, in Contract governance, for Test design's MicrocksUnavailableException.
/// Refusal: Microcks does not answer the reads of the audits. The adapter that reads Microcks through Test design translates
/// its refusal into this one, so that Contract governance catches only its own. The audit goes on with the other sources;
/// the correction of a contract Microcks holds stops, the contract being out of reach rather than gone.
/// </summary>
public sealed class ImportedContractsUnavailableException : Exception
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "MicrocksUnavailable";

    public ImportedContractsUnavailableException()
        : base(Reason)
    {
    }

    public ImportedContractsUnavailableException(Exception cause)
        : base(Reason, cause)
    {
    }
}
