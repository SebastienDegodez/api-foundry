using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Query: what the generation of the typed client of an API in a language is made of (FR-401, FR-410, EP-004-S02), before
/// anything is written: <c>foundry client generate &lt;api&gt; --lang &lt;language&gt;</c>.
/// </summary>
public sealed record PlanApiClientQuery(ApiName Api, string Language);
