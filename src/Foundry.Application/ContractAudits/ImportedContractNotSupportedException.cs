using Foundry.Application.Design.Published;

namespace Foundry.Application.ContractAudits;

/// <summary>
/// Stands in, in Contract governance, for Test design's ContractNotSupportedException.
/// Refusal: the contract Microcks holds is no OpenAPI contract the audits read. The adapter that reads Microcks through Test
/// design translates its refusal into this one, so that Contract governance catches only its own.
/// </summary>
public sealed class ImportedContractNotSupportedException : Exception
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "ContractNotSupported";

    public ImportedContractNotSupportedException()
        : base(Reason)
    {
    }

    public ImportedContractNotSupportedException(Exception cause)
        : base(Reason, cause)
    {
    }
}
