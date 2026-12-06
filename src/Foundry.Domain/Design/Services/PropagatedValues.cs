using Foundry.Domain.SharedKernel;
using System.Text.RegularExpressions;

namespace Foundry.Domain.Design;

/// <summary>
/// The values a step of an existing Arazzo sets on its example (E3.8): the identifiers the earlier steps propagate and the
/// values its criteria ask, each on the scalar field of the same normalized name, written against the field's schema, at
/// the rank of a technique, origin <c>arazzo &lt;expression&gt;</c>; a value the field's schema does not accept is not
/// written. The <c>id</c> of the body of <c>GET /orders/{orderId}</c> takes the value of <c>orderId</c>, and
/// <c>orderId</c> the value a criterion asks of that <c>id</c>. Built for one example; an object or an array is composed
/// from its members.
/// </summary>
internal sealed partial class PropagatedValues : IValueSource
{
    private const string Origin = "arazzo ";
    private const string Identifier = "id";

    private readonly OrderedDictionary<string, PropagatedSource> sources;

    internal PropagatedValues(IReadOnlyDictionary<string, PropagatedSource> sources)
    {
        this.sources = OrderedMaps.Copy(sources);
    }

    public ValueRank Rank => ValueRank.Technique;

    public ResolvedValue? ValueOf(ValueField field)
    {
        var type = field.Schema.Type;
        if (type.IsObject() || type.IsArray())
        {
            return null;
        }

        var normalized = ValueField.Normalized(field.Name);
        var source = sources.Where(pair => ValueField.Normalized(pair.Key) == normalized).Select(pair => pair.Value).FirstOrDefault()
            ?? IdentifierSource(field);
        return source is { } found && ScenarioCell.Accepted(field.Schema, found.Value)
            ? new ResolvedValue(
                ScenarioCell.Json(field.Schema, found.Value),
                new ValueOrigin(ValueRank.Technique, Origin + found.Expression))
            : null;
    }

    /// <summary>
    /// For the <c>id</c> of the response body of an operation whose path ends with its identifier (<c>GET
    /// /orders/{orderId}</c>), the value that identifier takes; for that identifier, the value a criterion asks of the
    /// <c>id</c>: the resource answered is the one the request names.
    /// </summary>
    private PropagatedSource? IdentifierSource(ValueField field) =>
        IdentifierOf(field.Operation) is { } parameter ? Named(field, parameter) : null;

    private PropagatedSource? Named(ValueField field, string parameter)
    {
        if (field.Path.Equals(ValuePath.ResponseBody().Property(Identifier)))
        {
            return Source(parameter);
        }

        return field.Path.Equals(ValuePath.Parameter(parameter)) ? Source(Identifier) : null;
    }

    private PropagatedSource? Source(string name) => sources.TryGetValue(name, out var source) ? source : null;

    /// <summary>
    /// The identifier the operation's path ends with: a parameter named as an identifier (<c>orderId</c>, <c>order_id</c>,
    /// <c>order-id</c>), not <c>{paid}</c> nor <c>{grid}</c>.
    /// </summary>
    internal static string? IdentifierOf(OperationKey operation)
    {
        var last = LastParameter().Match(operation.Value);
        return last.Success ? last.Groups[1].Value : null;
    }

    // The end anchor $ (no MULTILINE) also matches before one final line terminator: CRLF, LF, CR, NEL, LS or PS.
    [GeneratedRegex("/\\{([A-Za-z0-9]+(?:Id|ID|_id|-id|_ID|-ID))}(?:\\r\\n|[\\n\\r\\u0085\\u2028\\u2029])?\\z", RegexOptions.CultureInvariant)]
    private static partial Regex LastParameter();
}
