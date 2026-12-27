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
    /// <c>query-</c> or <c>body-</c>, until its names are free.
    /// </summary>
    internal static IEnumerable<NamedField> Of(
        IReadOnlyList<RequestField> fields, IReadOnlySet<string> pathParameters, IDesignAlgorithm algorithm)
    {
        var taken = new HashSet<string>();
        NamedField Named(RequestField field, string place) =>
            new(field, Free(field.Path.Text(), place, [.. algorithm.Values(field.Schema).Select(value => value.CaseName)], taken));

        NamedField[] body = [.. fields.Where(field => field.IsInBody()).Select(field => Named(field, "body-"))];
        return [
            .. fields.Where(field => !field.IsInBody())
                .Select(field => Named(field, pathParameters.Contains(field.Path.Text()) ? "path-" : "query-")),
            .. body,
        ];
    }

    private static string Free(string name, string place, IReadOnlyList<string> cases, HashSet<string> taken)
    {
        if (cases.Any(value => taken.Contains(name + " " + value)))
        {
            return Free(place + name, place, cases, taken);
        }

        taken.UnionWith(cases.Select(value => name + " " + value));
        return name;
    }
}
