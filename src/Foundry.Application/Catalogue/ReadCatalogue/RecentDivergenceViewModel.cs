using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// A divergence line of the « Changements récents » panel (EP-001-S21, FR-102, Q3): the API, the operation, the rule of
/// <c>diff.classifier v1</c> that found it, the part of the call (<c>request</c> or a status) and the field, empty for a
/// status, and when the pass first saw it (« écart · acme-orders · GET /orders/{id} · status : une valeur hors de son
/// enum · 2026-12-08 »). Names only, never a value of the traffic.
/// </summary>
public sealed record RecentDivergenceViewModel(ApiName Api, string Operation, string Rule, string Part, string Field, DateTimeOffset SeenAt)
{
    /// <summary>The divergence lines the panel shows at most.</summary>
    public const int Most = 10;

    public static RecentDivergenceViewModel Of(RecentDivergence recent)
    {
        var (api, ((operation, (rule, (part, field))), seenAt)) = recent;
        return new(api, operation.Value, rule, part, field, seenAt);
    }
}
