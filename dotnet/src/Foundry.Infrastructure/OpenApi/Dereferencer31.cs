namespace Foundry.Infrastructure.OpenApi;

/// <summary>
/// What swagger-parser does to an OpenAPI 3.1 document before it resolves it fully (<c>OpenAPIDereferencer31</c> and its
/// <c>OpenAPI31Traverser</c>), ported as the bytecode reads. <c>traverseSchema</c> keeps two structures keyed by the
/// <em>structure</em> of a schema (Java's <c>equals</c>), not by its identity: <c>visiting</c>, the schemas being traversed (a
/// schema equal to one of them is returned as it is: this is what cuts a recursive reference), and <c>visitedMap</c>, a copy of
/// the result of every schema traversed (a schema equal to a key is answered by that copy, whatever the place it is met in: a
/// reference expanded once is expanded the same everywhere after). A reference to a schema of the components becomes a
/// fresh copy of the schema it names, read again from the text, and the properties and items of that copy are traversed in turn.
/// Paths first, then the components, as Java walks them.
/// </summary>
internal sealed class Dereferencer31(SwDocument document)
{
    private const string Schemas = "#/components/schemas/";

    private readonly HashSet<string> visiting = new(StringComparer.Ordinal);

    private readonly Dictionary<string, Sw> visited = new(StringComparer.Ordinal);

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

        foreach (var name in document.Schemas.Keys.ToList())
        {
            document.Schemas[name] = Traverse(document.Schemas[name])!;
        }

        foreach (var response in document.Responses.Values)
        {
            Content(response.Content);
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

    private Sw? Root(Sw? schema) => Traverse(schema);

    /// <summary><c>traverseSchema</c>: the schema that replaces <paramref name="schema"/>.</summary>
    private Sw? Traverse(Sw? schema)
    {
        if (schema is null)
        {
            return null;
        }

        ReadingLimits.Spend();
        var key = Canon(schema);
        if (visiting.Contains(key))
        {
            return schema;
        }

        if (visited.TryGetValue(key, out var known))
        {
            return known;
        }

        visiting.Add(key);
        var result = schema;
        if (schema.Ref is { } reference
            && reference.StartsWith(Schemas, StringComparison.Ordinal)
            && pristine.TryGetValue(reference[Schemas.Length..], out var target))
        {
            // ReferenceVisitor.resolveRef: the target is read afresh, and the fresh copy goes through traverseSchema as a whole.
            result = Traverse(target.Clone())!;
        }

        if (result.Properties is not null)
        {
            foreach (var name in result.Properties.Keys.ToList())
            {
                result.Properties[name] = Traverse(result.Properties[name])!;
            }
        }

        if (result.Items is not null)
        {
            result.Items = Traverse(result.Items);
        }

        result.StructureText = null;
        visited[Canon(schema)] = result.Clone();
        visiting.Remove(key);
        return result;
    }

    /// <summary>The structure of a schema (Java's <c>equals</c> over what the reader holds); each node costs its length, so the text of a dense graph is refused before it is built.</summary>
    private static string Canon(Sw schema)
    {
        ReadingLimits.Spend();
        if (schema.StructureText is { } known)
        {
            return known;
        }

        var text = string.Join(
            '|',
            schema.Ref,
            schema.Type,
            schema.Types is null ? null : string.Join(',', schema.Types),
            schema.Format,
            schema.Required is null ? null : string.Join(',', schema.Required),
            schema.Enum is null ? null : string.Join(',', schema.Enum),
            schema.Example?.Json,
            schema.Minimum?.ToString(),
            schema.Maximum?.ToString(),
            schema.MultipleOf?.ToString(),
            schema.ExclusiveMinimumValue?.ToString(),
            schema.ExclusiveMaximumValue?.ToString(),
            schema.MinLength,
            schema.MaxLength,
            schema.Pattern,
            schema.Properties is null ? null : "{" + string.Join(',', schema.Properties.Select(property => property.Key + ":" + Canon(property.Value))) + "}",
            schema.Items is null ? null : "[" + Canon(schema.Items) + "]");
        ReadingLimits.Spend(text.Length / 64);
        schema.StructureText = text;
        return text;
    }
}
