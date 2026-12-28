using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Query: the list of the guides of an API for an agent, in Markdown (P2.1): the guides as <see cref="ReadApiGuidesUseCase"/> just answered
/// them to the entry point, written in a language.
/// </summary>
public sealed record WriteGuidesContextQuery(ApiName Api, ApiGuidesViewModel Guides, Language Language);
