using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Query: one guide of an API for an agent, in Markdown (P2.1): the guide as <see cref="ReadApiGuideUseCase"/> just answered it to the entry
/// point, written in a language.
/// </summary>
public sealed record WriteGuideContextQuery(ApiName Api, ApiGuideViewModel Guide, Language Language);
