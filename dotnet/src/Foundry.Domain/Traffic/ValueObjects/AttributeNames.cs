
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Traffic;

/// <summary>
/// The names of the span attributes that may carry one value, in the order they are read: the OpenTelemetry name first,
/// then the aliases a team configured (<c>http.response.body.content</c>, then <c>response_body</c>) (E2.2).
/// </summary>
public sealed record AttributeNames
{
    public AttributeNames(IEnumerable<string> names)
    {
        Names = [.. names];
    }

    public ValueList<string> Names { get; }

    /// <summary>The OpenTelemetry name, followed by the aliases not already named.</summary>
    internal static AttributeNames Of(string standard, IEnumerable<string> aliases) =>
        new(new[] { standard }.Concat(aliases.Select(text => text.Trim())).Where(name => name.Length > 0).Distinct());
}
