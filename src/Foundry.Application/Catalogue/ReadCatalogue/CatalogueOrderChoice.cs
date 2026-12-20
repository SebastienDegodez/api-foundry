namespace Foundry.Application.Catalogue;

/// <summary>
/// The order of the catalogue the person chose (FR-101, NFR-03): by name, regardless of case, or by last verification,
/// the API whose contract / traffic divergences were checked most recently first, those never checked last.
/// </summary>
public enum CatalogueOrderChoice
{
    Name,
    LastVerification,
}
