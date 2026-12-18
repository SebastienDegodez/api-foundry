using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Query: the context of an API for an agent, in Markdown (FR-201, NFR-03, NFR-05): its card in the catalogue and its page,
/// as <see cref="ReadCatalogueUseCase"/> and <see cref="ReadApiOperationUseCase"/> just answered them to the entry point,
/// written in a language. The two documents are the only projection; this query reads nothing else.
/// </summary>
public sealed record WriteApiContextQuery(CatalogueViewModel Catalogue, ApiOperationViewModel Page, Language Language);
