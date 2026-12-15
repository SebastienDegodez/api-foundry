using Foundry.Application.Design.Published;

namespace Foundry.Application.ImportedApis;

/// <summary>
/// Stands in, in the imported APIs listing, for Test design's MicrocksUnavailableException.
/// Refusal: Microcks does not answer. The adapter that reads Microcks through Test design translates its refusal into this
/// one, so that the listing catches only its own.
/// </summary>
public sealed class ImportedApisUnavailableException : Exception
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "MicrocksUnavailable";

    public ImportedApisUnavailableException()
        : base(Reason)
    {
    }

    public ImportedApisUnavailableException(Exception cause)
        : base(Reason, cause)
    {
    }
}
