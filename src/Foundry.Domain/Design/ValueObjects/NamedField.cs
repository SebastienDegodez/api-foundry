namespace Foundry.Domain.Design;

/// <summary>
/// A scalar field of a request, and the name its designed examples carry: its written name, unless another field of the
/// request already gives an example that name with one of the same cases.
/// </summary>
internal sealed record NamedField(RequestField Field, string Name)
{
    /// <summary>
    /// These fields in their order, each named so that no two of its examples and of the others' have the same name: the
    /// fields of the body are named first, and the one that comes second is prefixed by its place, <c>path-</c>,
    /// <c>query-</c> or <c>body-</c>, until its names are free. <paramref name="cases"/> gives the cases of the examples a
    /// field has.
    /// </summary>
    internal static IEnumerable<NamedField> Of(
        IReadOnlyList<RequestField> fields, IReadOnlySet<string> pathParameters, Func<RequestField, IEnumerable<string>> cases)
    {
        var taken = new HashSet<string>();
        var names = new Dictionary<RequestField, string>(ReferenceEqualityComparer.Instance);
        foreach (var field in fields.OrderBy(field => field.IsInBody() ? 0 : 1))
        {
            string[] own = [.. cases(field)];
            names[field] = Free(field.Path.Text(), Place(field, pathParameters), own, taken);
            taken.UnionWith(own.Select(value => names[field] + " " + value));
        }

        return fields.Select(field => new NamedField(field, names[field]));
    }

    private static string Place(RequestField field, IReadOnlySet<string> pathParameters) =>
        (field.IsInBody(), pathParameters.Contains(field.Path.Text())) switch
        {
            (true, _) => "body-",
            (_, true) => "path-",
            _ => "query-",
        };

    private static string Free(string name, string place, IReadOnlyList<string> cases, IReadOnlySet<string> taken) =>
        cases.Any(value => taken.Contains(name + " " + value)) ? Free(place + name, place, cases, taken) : name;
}
