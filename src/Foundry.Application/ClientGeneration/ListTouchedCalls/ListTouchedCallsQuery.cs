using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Query: which lines of the repository's .NET code the breaking changes of this version of an API touch (FR-505):
/// <c>foundry migrate &lt;api&gt; --to &lt;version&gt;</c>.
/// </summary>
public sealed record ListTouchedCallsQuery(ApiName Api, ApiVersion To);
