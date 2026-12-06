namespace Foundry.Infrastructure.OpenApi;

/// <summary>
/// What swagger-parser does to an OpenAPI 3.1 document before it resolves it fully (<c>OpenAPIDereferencer31</c>): every
/// schema <c>$ref</c> that stays inside the document is replaced by the schema it names, read afresh from the text, and the
/// references met inside that copy are replaced in turn; a reference back to a schema being expanded stays a bare reference
/// (swagger-parser recognises the schema it is already traversing). The properties and the items are what the contract reader
/// keeps of a 3.1 schema, so they are what is walked. Paths first, then the components, as Java walks them. Java also caches
/// each traversal by the structure of the schema (a traversal that changed nothing makes an equal schema met later be
/// returned as it is): <c>unchanged</c> keeps those structures.
/// </summary>
internal sealed class Dereferencer31(SwDocument document)
{
    private const string Schemas = "#/components/schemas/";

    private readonly HashSet<string> unchanged = new(StringComparer.Ordinal);

    private readonly Dictionary<string, Sw> pristine = document.Schemas.ToDictionary(entry => entry.Key, entry => entry.Value.Clone(), StringComparer.Ordinal);

    public void Run()
    {
        foreach (var path in document.Paths?.Values ?? Enumerable.Empty<SwPath>())
        {
            foreach (var parameter in path.Parameters)
            {
                Parameter(parameter);
            }

            foreach (var operation in path.Operations.Select(operation => operation.Value))
            {
                foreach (var parameter in operation.Parameters)
                {
                    Parameter(parameter);
                }

                Content(operation.Body?.Content);
                foreach (var response in operation.Responses?.Values ?? Enumerable.Empty<SwResponse>())
                {
                    Content(response.Content);
                }
            }
        }

        foreach (var parameter in document.Parameters.Values)
        {
            Parameter(parameter);
        }

        foreach (var body in document.RequestBodies.Values)
        {
            Content(body.Content);
        }

        foreach (var response in document.Responses.Values)
        {
            Content(response.Content);
        }

        foreach (var schema in document.Schemas)
        {
            if (!unchanged.Contains(Canon(pristine[schema.Key])))
            {
                Inner(schema.Value, []);
            }
        }
    }

    private void Parameter(SwParameter parameter) => parameter.Schema = Root(parameter.Schema);

    private void Content(OrderedDictionary<string, SwMedia>? content)
    {
        foreach (var media in content?.Values ?? Enumerable.Empty<SwMedia>())
        {
            media.Schema = Root(media.Schema);
        }
    }

    private Sw? Root(Sw? schema) => schema is null ? null : Child(schema, []);

    private Sw Child(Sw schema, List<string> chain)
    {
        if (schema.Ref is { } reference)
        {
            if (!reference.StartsWith(Schemas, StringComparison.Ordinal))
            {
                return schema;
            }

            var name = reference[Schemas.Length..];
            if (chain.Contains(name) || !pristine.TryGetValue(name, out var target))
            {
                return schema;
            }

            var fresh = target.Clone();
            var before = Canon(fresh);
            if (unchanged.Contains(before))
            {
                return fresh;
            }

            Inner(fresh, [.. chain, name]);
            if (Canon(fresh) == before)
            {
                unchanged.Add(before);
            }

            return fresh;
        }

        Inner(schema, chain);
        return schema;
    }

    private void Inner(Sw schema, List<string> chain)
    {
        if (schema.Properties is not null)
        {
            foreach (var name in schema.Properties.Keys.ToList())
            {
                schema.Properties[name] = Child(schema.Properties[name], chain);
            }
        }

        if (schema.Items is not null)
        {
            schema.Items = Child(schema.Items, chain);
        }
    }

    /// <summary>The structure of a schema, as far as the walk and the reader see it.</summary>
    private static string Canon(Sw schema) =>
        string.Join(
            '|',
            schema.Ref,
            schema.Type,
            schema.Types is null ? null : string.Join(',', schema.Types),
            schema.Format,
            schema.Required is null ? null : string.Join(',', schema.Required),
            schema.Properties is null ? null : "{" + string.Join(',', schema.Properties.Select(property => property.Key + ":" + Canon(property.Value))) + "}",
            schema.Items is null ? null : "[" + Canon(schema.Items) + "]");
}
