using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Query: what the generation of the typed client of an API in a language is made of (FR-401, FR-405, FR-410, EP-004-S02,
/// EP-004-S04), before anything is written: <c>foundry client generate &lt;api&gt; --lang &lt;language&gt;</c>, with the
/// operations asked by <c>--ops</c> (none: those of the lock, else all) and whether <c>--update</c> moves the lock to the
/// contract in force.
/// </summary>
public sealed record PlanApiClientQuery(ApiName Api, string Language)
{
    /// <summary>The texts of <c>--ops</c>, each one name or several separated by commas.</summary>
    public IReadOnlyList<string> Operations { get; init; } = [];

    public bool Update { get; init; }
}
