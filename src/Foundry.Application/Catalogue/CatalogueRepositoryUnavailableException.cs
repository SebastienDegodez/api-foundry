using Foundry.Application.Design.Published;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Stands in, in Catalogue, for the forge's RepositoryUnavailableException.
/// The forge of a bound repository does not answer (FR-301). The adapter that reads the repository translates the refusal of
/// the other context into this one, so that the catalogue catches only its own.
/// </summary>
public sealed class CatalogueRepositoryUnavailableException : Exception
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "CatalogueRepositoryUnavailable";

    public CatalogueRepositoryUnavailableException()
        : base(Reason)
    {
    }

    public CatalogueRepositoryUnavailableException(Exception cause)
        : base(Reason, cause)
    {
    }
}
