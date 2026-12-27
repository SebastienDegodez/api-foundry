using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The headers a request of an operation declares, by name, in contract order, and those it must send (#965). Kept apart
/// from its path and query parameters, so that a header and a parameter of the same name stay distinct; a header the
/// contract declares twice, whatever its case, is given once by the reader. Neither <c>Accept</c>, <c>Content-Type</c> and
/// <c>Authorization</c>, which OpenAPI ignores as parameters, nor the header of a credential is one of them.
/// </summary>
public sealed class HeaderSpecifications
{
    private readonly OrderedDictionary<string, SchemaSpecification> headers;
    private readonly HashSet<string> required;

    public HeaderSpecifications(IReadOnlyDictionary<string, SchemaSpecification> headers, IEnumerable<string> required)
    {
        this.headers = OrderedMaps.Copy(headers);
        this.required = [.. required];
    }

    public static HeaderSpecifications None() => new(new Dictionary<string, SchemaSpecification>(), []);

    /// <summary>The names of its headers and of the fields within them, in contract order.</summary>
    internal IEnumerable<string> FieldNames() => headers.SelectMany(header => header.Value.FieldNames().Prepend(header.Key));

    /// <summary>Whether it is one of its headers, in any case.</summary>
    internal bool Declares(string name) => headers.Keys.Contains(name, StringComparer.OrdinalIgnoreCase);

    /// <summary>The names of the headers a request must send, in contract order.</summary>
    internal IEnumerable<string> Required() => headers.Keys.Where(required.Contains);

    /// <summary>The text of each header a nominal request sends: the required ones, and the optional ones of a complete example (E1.16).</summary>
    internal IReadOnlyDictionary<string, string> NominalValues(ExampleValues values)
    {
        var sent = new OrderedDictionary<string, string>();
        foreach (var (name, schema) in headers)
        {
            if (values.Header(name, schema, required.Contains(name)) is { } text)
            {
                sent[name] = text;
            }
        }

        return sent;
    }

    /// <summary>A note <c>OutsideContract</c> for each scalar header whose schema rejects the scenario value naming it (E1.3).</summary>
    internal IEnumerable<ValueNote> Rejected(IReadOnlyDictionary<string, string> cells) => headers
        .Where(header => header.Value.IsScalar())
        .Where(header => ScenarioCell.Named(cells, header.Key) is { } text && !ScenarioCell.Accepted(header.Value, text))
        .Select(header => new ValueNote(ValuePath.Header(header.Key), ValueNote.OutsideContract));
}
