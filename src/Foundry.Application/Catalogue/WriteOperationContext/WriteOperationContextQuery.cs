using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Query: the context of an operation for an agent, in Markdown (FR-201, NFR-05): the page of the operation, as
/// <see cref="ReadApiOperationUseCase"/> just answered it to the entry point, written in a language. The page is the only
/// projection; this query reads nothing else.
/// </summary>
public sealed record WriteOperationContextQuery(ApiOperationViewModel Page, Language Language);
