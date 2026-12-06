using System.Runtime.CompilerServices;

namespace Foundry.Infrastructure.OpenApi;

/// <summary>
/// swagger-parser's <c>ResolverFully</c> (<c>resolve</c> and <c>resolveFully</c> on, combinators aggregated), for the
/// references that stay inside the document: a <c>$ref</c> to a schema is replaced by the schema it names, once resolved;
/// a reference met while its own schema is being resolved stays a bare reference; an <c>allOf</c> (or several combinators)
/// is merged into one schema. The results are cached as in Java, so what a recursive schema looks like depends on the
/// order in which paths, operations, parameters and responses are met: this order is Java's.
/// </summary>
internal sealed class SwaggerResolver(SwDocument document)
{
    private readonly Dictionary<string, Sw> resolvedModels = new(StringComparer.Ordinal);
    private readonly Dictionary<Sw, Sw> resolvedSchemas = new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<Sw> inProgress = new(ReferenceEqualityComparer.Instance);

    /// <summary><c>resolveFully(openAPI)</c>: every path, then its operations in <c>readOperations</c> order.</summary>
    public void ResolveAll()
    {
        if (document.V31)
        {
            new Dereferencer31(document).Run();
        }

        try
        {
            foreach (var path in document.Paths?.Values ?? Enumerable.Empty<SwPath>())
            {
                for (var at = 0; at < path.Parameters.Count; at++)
                {
                    path.Parameters[at] = Parameter(path.Parameters[at]);
                }

                foreach (var operation in path.Operations.Select(operation => operation.Value))
                {
                    Operation(operation);
                }
            }
        }
        catch (ResolutionAbortedException)
        {
            // Java: an exception of resolveFully ends it where it is; what it has not reached stays unresolved.
        }
    }

    private void Operation(SwOperation operation)
    {
        for (var at = 0; at < operation.Parameters.Count; at++)
        {
            operation.Parameters[at] = Parameter(operation.Parameters[at]);
        }

        if (operation.Body is { } body)
        {
            operation.Body = body.Ref is null ? body : document.RequestBodies.GetValueOrDefault(DefinitionName(body.Ref), body);
            foreach (var media in operation.Body.Content?.Values ?? Enumerable.Empty<SwMedia>())
            {
                media.Schema = Resolve(media.Schema) ?? media.Schema;
            }
        }

        if (operation.Responses is null)
        {
            return;
        }

        foreach (var status in operation.Responses.Keys.ToList())
        {
            var response = operation.Responses[status];
            response = response.Ref is null ? response : document.Responses.GetValueOrDefault(DefinitionName(response.Ref), response);
            operation.Responses[status] = response;
            foreach (var media in response.Content?.Values ?? Enumerable.Empty<SwMedia>())
            {
                media.Schema = Resolve(media.Schema) ?? media.Schema;
                ResolveExamples(media);
            }
        }
    }

    /// <summary><c>resolveExample</c>: a named example that is a reference becomes the example it names; one that names none stays as it is (a reference with no value).</summary>
    private void ResolveExamples(SwMedia media)
    {
        if (media.Examples is null)
        {
            return;
        }

        foreach (var name in media.Examples.Keys.ToList())
        {
            if (media.Examples[name].Ref is { } reference)
            {
                media.Examples[name] = document.Examples.GetValueOrDefault(DefinitionName(reference)) ?? media.Examples[name];
            }
        }
    }

    private SwParameter Parameter(SwParameter parameter)
    {
        var resolved = parameter.Ref is null ? parameter : document.Parameters.GetValueOrDefault(DefinitionName(parameter.Ref), parameter);
        if (resolved.Schema is not null)
        {
            resolved.Schema = Resolve(resolved.Schema);
        }

        return resolved;
    }

    private static string DefinitionName(string reference) => reference[(reference.LastIndexOf('/') + 1)..];

    /// <summary><c>resolveSchema</c>: the cache of the schemas resolved, the schemas being resolved answering themselves.</summary>
    public Sw? Resolve(Sw? schema)
    {
        if (schema is null)
        {
            return null;
        }

        ReadingLimits.Spend();
        if (resolvedSchemas.TryGetValue(schema, out var known))
        {
            return known;
        }

        if (inProgress.Contains(schema))
        {
            return schema;
        }

        inProgress.Add(schema);
        try
        {
            var resolved = Impl(schema);
            resolvedSchemas[schema] = resolved;
            return resolved;
        }
        finally
        {
            inProgress.Remove(schema);
        }
    }

    private Sw Impl(Sw schema)
    {
        if (schema.Ref is { } reference)
        {
            return Reference(schema, reference);
        }

        if (schema.V31)
        {
            return Impl31(schema);
        }

        switch (schema.Kind)
        {
            case SwKind.Array:
                schema.Items = Resolve(schema.Items);
                return schema;
            case SwKind.Map:
                if (schema.AdditionalProperties is Sw additional)
                {
                    schema.AdditionalProperties = Resolve(additional);
                }

                break;
            case SwKind.Object:
                if (schema.Properties is not null)
                {
                    var resolved = new OrderedDictionary<string, Sw>(StringComparer.Ordinal);
                    foreach (var name in schema.Properties.Keys.ToList())
                    {
                        var property = schema.Properties[name];
                        if (!ReferenceEquals(schema, property))
                        {
                            resolved[name] = Resolve(property)!;
                        }
                    }

                    schema.Properties = resolved;
                }

                return schema;
        }

        var result = schema.Kind == SwKind.Composed ? Composed(schema) : schema;
        return Properties(result);
    }

    /// <summary>A 3.1 schema is a <c>JsonSchema</c>: none of the classes <c>resolveSchemaImpl</c> tells apart, so only its properties are resolved (its items were dereferenced before).</summary>
    private Sw Impl31(Sw schema) => Properties(schema);

    private Sw Reference(Sw schema, string reference)
    {
        Sw? target;
        string key;
        if (reference.Contains("/properties/", StringComparison.Ordinal))
        {
            // reference.split("/")[3], then the parent's properties: an index out of bounds or a null pointer ends the resolution.
            var parts = reference.Split('/').ToList();
            while (parts.Count > 0 && parts[^1].Length == 0)
            {
                parts.RemoveAt(parts.Count - 1);
            }

            var parent = parts.Count > 3 ? document.Schemas.GetValueOrDefault(parts[3]) : null;
            if (parent?.Properties is null)
            {
                throw new ResolutionAbortedException();
            }

            key = DefinitionName(reference);
            target = parent.Properties.GetValueOrDefault(key);
        }
        else
        {
            key = DefinitionName(reference);
            target = document.Schemas.GetValueOrDefault(key);
        }

        if (target is null)
        {
            return schema;
        }

        if (resolvedModels.TryGetValue(key, out var known))
        {
            return known;
        }

        resolvedModels[key] = schema;
        var model = Resolve(target)!;
        resolvedModels[key] = model;
        document.Schemas[key] = model;
        return model;
    }

    /// <summary>The tail of <c>resolveSchemaImpl</c>: the properties of any other schema, resolved in place.</summary>
    private Sw Properties(Sw schema)
    {
        if (schema.Properties is null)
        {
            return schema;
        }

        var resolved = new OrderedDictionary<string, Sw>(StringComparer.Ordinal);
        foreach (var name in schema.Properties.Keys.ToList())
        {
            resolved[name] = Resolve(schema.Properties[name])!;
        }

        foreach (var entry in resolved)
        {
            if (ReferenceEquals(entry.Value.Properties, schema.Properties) && entry.Value.Properties is not null)
            {
                schema.AddProperty(entry.Key, new Sw(SwKind.Object, false) { Type = "object" });
                continue;
            }

            // ParseOptions.explicitObjectSchema (on by default): a property that declares no type is an object.
            if (!HasType(entry.Value))
            {
                if (entry.Value.V31)
                {
                    (entry.Value.Types ??= []).Add("object");
                }
                else
                {
                    entry.Value.Type = "object";
                }
            }

            schema.AddProperty(entry.Key, entry.Value);
        }

        return schema;
    }

    private static bool HasType(Sw schema) => schema.V31 ? schema.Types is { Count: > 0 } : schema.Type is not null;

    private Sw Composed(Sw composed)
    {
        var hasAllOf = composed.AllOf is not null;
        var hasAnyOf = composed.AnyOf is not null;
        var hasOneOf = composed.OneOf is not null;
        var several = (hasAllOf && hasAnyOf) || (hasAllOf && hasOneOf) || (hasAnyOf && hasOneOf);
        if (!hasAllOf && !several)
        {
            composed.OneOf = composed.OneOf?.Select(member => Resolve(member)!).ToList();
            composed.AnyOf = composed.AnyOf?.Select(member => Resolve(member)!).ToList();
            return composed;
        }

        var model = Sw.Create(composed.Type, composed.Format);
        var examples = new List<Ex>();
        if (hasAllOf)
        {
            Aggregate(model, composed.AllOf!, examples);
        }

        if (hasOneOf)
        {
            Aggregate(model, composed.OneOf!, examples);
        }

        if (hasAnyOf)
        {
            Aggregate(model, composed.AnyOf!, examples);
        }

        if (composed.Example is { } own)
        {
            model.SetExample(own);
        }
        else if (examples.Count > 0)
        {
            model.SetExample(ExampleSet(examples));
        }

        if (composed.Properties is not null)
        {
            if (model.Properties is null)
            {
                model.Properties = JavaHashOrder.Of(composed.Properties);
            }
            else
            {
                foreach (var property in composed.Properties)
                {
                    model.Properties[property.Key] = property.Value;
                }
            }
        }

        if (composed.Required is not null)
        {
            model.Required ??= [];
            model.Required.AddRange(composed.Required);
        }

        return model;
    }

    /// <summary><c>aggregateSchemaCombinators</c>: what each member declares is copied into the model, the later members over the earlier ones.</summary>
    private void Aggregate(Sw model, List<Sw> members, List<Ex> examples)
    {
        var required = new List<string>();
        foreach (var member in members)
        {
            var resolved = Resolve(member)!;
            if (resolved.Properties is not null)
            {
                foreach (var name in resolved.Properties.Keys.ToList())
                {
                    model.AddProperty(name, Resolve(resolved.Properties[name])!);
                }

                if (resolved.Required is not null)
                {
                    required.AddRange(resolved.Required);
                }
            }

            if (member.AllOf is not null)
            {
                Aggregate(model, member.AllOf, examples);
            }

            if (member.OneOf is not null)
            {
                Aggregate(model, member.OneOf, examples);
            }

            if (member.AnyOf is not null)
            {
                Aggregate(model, member.AnyOf, examples);
            }

            Copy(model, resolved, examples);
        }

        if (required.Count > 0)
        {
            model.SetRequired([.. model.Required ?? [], .. JavaHashOrder.OfNames(required)]);
        }
    }

    private static void Copy(Sw model, Sw resolved, List<Ex> examples)
    {
        model.Enum = resolved.Enum ?? model.Enum;
        if (resolved.Example is { } example && !examples.Contains(example))
        {
            examples.Add(example);
        }

        model.Maximum = resolved.Maximum ?? model.Maximum;
        model.ExclusiveMaximum = resolved.ExclusiveMaximum ?? model.ExclusiveMaximum;
        model.Minimum = resolved.Minimum ?? model.Minimum;
        model.ExclusiveMinimum = resolved.ExclusiveMinimum ?? model.ExclusiveMinimum;
        model.MaxLength = resolved.MaxLength ?? model.MaxLength;
        model.MinLength = resolved.MinLength ?? model.MinLength;
        model.Pattern = resolved.Pattern ?? model.Pattern;
        model.Type = resolved.Type ?? model.Type;
        model.Format = resolved.Format ?? model.Format;
        model.Nullable = resolved.Nullable ?? model.Nullable;
        model.ExclusiveMaximumValue = resolved.ExclusiveMaximumValue ?? model.ExclusiveMaximumValue;
        model.ExclusiveMinimumValue = resolved.ExclusiveMinimumValue ?? model.ExclusiveMinimumValue;
    }

    /// <summary>A <c>HashSet</c> of the examples, as Jackson writes it and as <c>toString</c> shows it.</summary>
    private static Ex ExampleSet(List<Ex> examples)
    {
        var ordered = JavaHashOrder.OfExamples(examples);
        return new Ex("[" + string.Join(',', ordered.Select(example => example.Json)) + "]", "[" + string.Join(", ", ordered.Select(example => example.Text)) + "]", false);
    }
}

/// <summary>
/// The iteration order of a Java <c>HashMap</c> or <c>HashSet</c>: by bucket of the table, then by insertion. A set filled by
/// <c>add</c> starts with 16 buckets and doubles when it holds more than three quarters of them; a map filled by
/// <c>putAll</c> sizes its table once, for the whole.
/// </summary>
internal static class JavaHashOrder
{
    public static OrderedDictionary<string, Sw> Of(OrderedDictionary<string, Sw> properties)
    {
        var map = new OrderedDictionary<string, Sw>(StringComparer.Ordinal);
        var names = properties.Keys.ToList();
        var wanted = (int)((names.Count / 0.75f) + 1f);
        var capacity = 1;
        while (capacity < wanted)
        {
            capacity <<= 1;
        }

        foreach (var name in Ordered(names, names.Select(JavaHash.Of).ToList(), capacity))
        {
            map[name] = properties[name];
        }

        return map;
    }

    /// <summary>The names of a <c>HashSet</c> they were added to.</summary>
    public static IReadOnlyList<string> OfNames(IEnumerable<string> names)
    {
        var distinct = names.Distinct().ToList();
        return [.. Ordered(distinct, distinct.Select(JavaHash.Of).ToList(), AddedCapacity(distinct.Count))];
    }

    /// <summary>The examples of a <c>HashSet</c> they were added to.</summary>
    public static IReadOnlyList<Ex> OfExamples(List<Ex> examples) =>
        [.. Ordered(examples, examples.Select(example => example.Hash).ToList(), AddedCapacity(examples.Count))];

    private static int AddedCapacity(int size)
    {
        var capacity = 16;
        while (size > capacity * 3 / 4)
        {
            capacity <<= 1;
        }

        return capacity;
    }

    private static IEnumerable<T> Ordered<T>(List<T> items, List<int> hashes, int capacity) =>
        items.Select((item, at) => (item, at, bucket: (hashes[at] ^ (int)((uint)hashes[at] >> 16)) & (capacity - 1)))
            .OrderBy(entry => entry.bucket).ThenBy(entry => entry.at).Select(entry => entry.item);
}

/// <summary>The end of <c>resolveFully</c> where Java's would have thrown (an index out of bounds, a null pointer).</summary>
internal sealed class ResolutionAbortedException : Exception
{
    public ResolutionAbortedException()
    {
    }

    public ResolutionAbortedException(string message)
        : base(message)
    {
    }

    public ResolutionAbortedException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
