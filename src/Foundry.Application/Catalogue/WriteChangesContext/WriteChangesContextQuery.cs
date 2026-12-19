using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Query: the « Changements » page of an API for an agent, in Markdown (FR-201, FR-301, FR-304, NFR-03, NFR-05): the page
/// as <see cref="ReadApiChangesUseCase"/> just answered it to the entry point, written in a language. That document is the
/// only projection; this query reads nothing else.
/// </summary>
public sealed record WriteChangesContextQuery(ApiName Api, ApiChangesViewModel Page, Language Language);
