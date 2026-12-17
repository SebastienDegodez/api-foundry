using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Query: the index of the catalogue for an agent (FR-202, NFR-02, NFR-03): the internal view of the catalogue, as
/// <see cref="ReadCatalogueUseCase"/> just answered it to the entry point, written in a language as a text file that
/// points to the Markdown of each API. The catalogue is the only projection; this query reads nothing else.
/// </summary>
public sealed record WriteCatalogueIndexQuery(CatalogueViewModel Catalogue, Language Language);
