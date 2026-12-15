using Foundry.Application.Design.Published;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Microcks does not answer the read of the version in force of an API (FR-301). Stands in, in Catalogue, for Test design's
/// <c>MicrocksUnavailableException</c>: the adapter translates it, so that the catalogue catches only its own. No pass
/// tolerates it: the step fails and the worker logs it.
/// </summary>
public sealed class CatalogueMicrocksUnavailableException : Exception
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "CatalogueMicrocksUnavailable";

    public CatalogueMicrocksUnavailableException()
        : base(Reason)
    {
    }

    public CatalogueMicrocksUnavailableException(Exception cause)
        : base(Reason, cause)
    {
    }
}
