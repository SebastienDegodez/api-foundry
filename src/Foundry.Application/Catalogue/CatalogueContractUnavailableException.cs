using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design.Published;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Stands in, in Catalogue, for Test design's ImportedApiNotFoundException, ContractNotSupportedException, ContractNotReadableException and MicrocksUnavailableException.
/// The contract of an API cannot be had now (FR-103, FR-301): Microcks does not answer, holds none of it, or holds a text that
/// is not an OpenAPI contract the catalogue can read. The adapter that reads the other contexts translates their refusals into
/// this one, so that the catalogue catches only its own.
/// </summary>
public sealed class CatalogueContractUnavailableException : Exception
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "CatalogueContractUnavailable";

    public CatalogueContractUnavailableException()
        : base(Reason)
    {
    }

    public CatalogueContractUnavailableException(Exception cause)
        : base(Reason, cause)
    {
    }
}
