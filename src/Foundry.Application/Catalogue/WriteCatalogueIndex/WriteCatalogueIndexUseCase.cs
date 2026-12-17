namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="WriteCatalogueIndexQuery"/> (FR-202, NFR-02, NFR-03): the index of the catalogue for an agent, one
/// entry per API of the internal view, each pointing to its Markdown.
/// </summary>
public sealed class WriteCatalogueIndexUseCase(IOperationContextWording wording)
{
    public string Handle(WriteCatalogueIndexQuery query)
    {
        _ = wording;
        _ = query;
        return string.Empty;
    }
}
