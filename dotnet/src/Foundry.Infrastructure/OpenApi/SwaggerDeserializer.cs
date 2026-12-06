using System.Numerics;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.OpenApi;

internal sealed class SwParameter
{
    public string? Ref { get; set; }

    public string? Name { get; set; }

    public string? In { get; set; }

    public Sw? Schema { get; set; }

    public Ex? Example { get; set; }

    public OrderedDictionary<string, SwExample>? Examples { get; set; }
}

internal sealed class SwMedia
{
    public Sw? Schema { get; set; }

    public Ex? Example { get; set; }

    public OrderedDictionary<string, SwExample>? Examples { get; set; }
}

internal sealed class SwBody
{
    public string? Ref { get; set; }

    public OrderedDictionary<string, SwMedia>? Content { get; set; }
}

internal sealed class SwResponse
{
    public string? Ref { get; set; }

    public OrderedDictionary<string, SwMedia>? Content { get; set; }

    /// <summary>The names of the headers, in the order written.</summary>
    public List<string> Headers { get; } = [];
}

internal sealed class SwOperation
{
    public List<SwParameter> Parameters { get; } = [];

    public SwBody? Body { get; set; }

    public OrderedDictionary<string, SwResponse>? Responses { get; set; }
}

internal sealed class SwPath
{
    public List<SwParameter> Parameters { get; } = [];

    /// <summary>The operations in the order <c>PathItem.readOperationsMap</c> gives them.</summary>
    public List<KeyValuePair<string, SwOperation>> Operations { get; } = [];
}

internal sealed class SwDocument
{
    public bool HasInfo { get; set; }

    /// <summary>Whether the document is OpenAPI 3.1 (swagger-parser dereferences it before it resolves it).</summary>
    public bool V31 { get; set; }

    public string? Title { get; set; }

    public string? Version { get; set; }

    public OrderedDictionary<string, SwPath>? Paths { get; set; }

    public OrderedDictionary<string, Sw> Schemas { get; } = new(StringComparer.Ordinal);

    public Dictionary<string, SwParameter> Parameters { get; } = new(StringComparer.Ordinal);

    public Dictionary<string, SwBody> RequestBodies { get; } = new(StringComparer.Ordinal);

    public Dictionary<string, SwResponse> Responses { get; } = new(StringComparer.Ordinal);

    public Dictionary<string, SwExample> Examples { get; } = new(StringComparer.Ordinal);
}

/// <summary>
/// What swagger-parser's <c>OpenAPIDeserializer</c> makes of the tree, for what the contract reader reads. Tolerant as it is: a
/// value of the wrong type is ignored, never an error. A number that is not finite (<c>1e400</c>) gives no
/// <c>BigDecimal</c> bound and an example written as the quoted text <c>Infinity</c>; <c>.inf</c> and <c>.nan</c> are refused
/// earlier, with the document.
/// </summary>
internal sealed class SwaggerDeserializer(bool v31)
{
    private static readonly string[] Methods = ["get", "put", "post", "delete", "options", "head", "patch", "trace"];

    public static SwDocument Read(Doc root)
    {
        var version = root.TextOf("openapi") ?? string.Empty;
        var reader = new SwaggerDeserializer(version.StartsWith("3.1", StringComparison.Ordinal));
        return reader.Document(root);
    }

    private SwDocument Document(Doc root)
    {
        var document = new SwDocument { V31 = v31 };
        if (root.Get("info") is { IsObject: true } info)
        {
            document.HasInfo = true;
            document.Title = GetString(info, "title");
            document.Version = GetString(info, "version");
        }

        if (root.Get("components") is { IsObject: true } components)
        {
            Each(components.Get("schemas"), (name, node) => Put(document.Schemas, name, Schema(node)));
            Each(components.Get("parameters"), (name, node) => Put(document.Parameters, name, Parameter(node)));
            Each(components.Get("requestBodies"), (name, node) => Put(document.RequestBodies, name, Body(node)));
            Each(components.Get("responses"), (name, node) => Put(document.Responses, name, Response(node)));
            Each(components.Get("examples"), (name, node) => Put(document.Examples, name, Example(node)));
        }

        if (root.Get("paths") is { IsObject: true } paths)
        {
            document.Paths = new OrderedDictionary<string, SwPath>(StringComparer.Ordinal);
            foreach (var path in paths.Fields.Where(field => field.Value.IsObject && !field.Key.StartsWith("x-", StringComparison.Ordinal)))
            {
                document.Paths[path.Key] = Path(path.Value);
            }
        }

        return document;
    }

    private static void Put<T>(IDictionary<string, T> target, string name, T? value)
        where T : class
    {
        if (value is not null)
        {
            target[name] = value;
        }
    }

    private static void Each(Doc? map, Action<string, Doc> action)
    {
        if (map is { IsObject: true })
        {
            foreach (var entry in map.Fields.Where(entry => entry.Value.IsObject))
            {
                action(entry.Key, entry.Value);
            }
        }
    }

    private SwPath Path(Doc node)
    {
        var path = new SwPath();
        path.Parameters.AddRange(Parameters(node));
        foreach (var method in Methods)
        {
            if (node.Get(method) is { IsObject: true } operation)
            {
                path.Operations.Add(KeyValuePair.Create(method.ToUpperInvariant(), Operation(operation)));
            }
        }

        return path;
    }

    private SwOperation Operation(Doc node)
    {
        var operation = new SwOperation();
        operation.Parameters.AddRange(Parameters(node));
        if (node.Get("requestBody") is { IsObject: true } body)
        {
            operation.Body = Body(body);
        }

        if (node.Get("responses") is { IsObject: true } responses)
        {
            operation.Responses = new OrderedDictionary<string, SwResponse>(StringComparer.Ordinal);
            foreach (var entry in responses.Fields.Where(entry => entry.Value.IsObject && !entry.Key.StartsWith("x-", StringComparison.Ordinal)))
            {
                operation.Responses[entry.Key] = Response(entry.Value);
            }
        }

        return operation;
    }

    private IEnumerable<SwParameter> Parameters(Doc node) =>
        node.Get("parameters") is { IsArray: true } list
            ? list.Items.Where(item => item.IsObject).Select(Parameter).OfType<SwParameter>()
            : [];

    /// <summary>A parameter without <c>in</c> is not one swagger-parser keeps.</summary>
    private SwParameter? Parameter(Doc node)
    {
        if (node.Get("$ref") is { IsText: true } reference)
        {
            return new SwParameter { Ref = reference.TextValue };
        }

        if (GetString(node, "in") is not { } place)
        {
            return null;
        }

        var parameter = new SwParameter { Name = GetString(node, "name"), In = place };
        if (node.Get("schema") is { IsObject: true } schema)
        {
            parameter.Schema = Schema(schema);
        }

        (parameter.Example, parameter.Examples) = Examples(node);
        return parameter;
    }

    private SwBody Body(Doc node)
    {
        var body = new SwBody();
        if (node.Get("$ref") is { IsText: true } reference)
        {
            body.Ref = reference.TextValue;
            return body;
        }

        body.Content = Content(node);
        return body;
    }

    private SwResponse Response(Doc node)
    {
        var response = new SwResponse();
        if (node.Get("$ref") is { IsText: true } reference)
        {
            response.Ref = reference.TextValue;
            return response;
        }

        response.Content = Content(node);
        if (node.Get("headers") is { IsObject: true } headers)
        {
            response.Headers.AddRange(headers.Fields.Where(header => header.Value.IsObject).Select(header => header.Key));
        }

        return response;
    }

    private OrderedDictionary<string, SwMedia>? Content(Doc node)
    {
        if (node.Get("content") is not { IsObject: true } content)
        {
            return null;
        }

        var media = new OrderedDictionary<string, SwMedia>(StringComparer.Ordinal);
        foreach (var entry in content.Fields.Where(entry => entry.Value.IsObject))
        {
            var type = new SwMedia();
            if (entry.Value.Get("schema") is { IsObject: true } schema)
            {
                type.Schema = Schema(schema);
            }

            (type.Example, type.Examples) = Examples(entry.Value);
            media[entry.Key] = type;
        }

        return media;
    }

    /// <summary>The named examples when there are some, the example otherwise: never both.</summary>
    private static (Ex? Example, OrderedDictionary<string, SwExample>? Examples) Examples(Doc node)
    {
        if (node.Get("examples") is { IsObject: true } named)
        {
            var examples = new OrderedDictionary<string, SwExample>(StringComparer.Ordinal);
            foreach (var entry in named.Fields.Where(entry => entry.Value.IsObject))
            {
                examples[entry.Key] = Example(entry.Value);
            }

            return (null, examples);
        }

        return (AnyExample(node.Get("example")), null);
    }

    private static SwExample Example(Doc node) =>
        node.Get("$ref") is { IsText: true } reference
            ? new SwExample { Ref = reference.TextValue }
            : new SwExample { Value = AnyExample(node.Get("value")) };

    /// <summary><c>getAnyExample</c>: a text, a boolean, an integer, a number as a <c>BigDecimal</c>, a container as it is; none for null.</summary>
    private static Ex? AnyExample(Doc? node)
    {
        if (node is null || node.Kind == DocKind.Null)
        {
            return null;
        }

        return node.Kind switch
        {
            DocKind.Text => new Ex(SwCasts.Quoted(node.TextValue!), node.TextValue!, true, JavaHash.Of(node.TextValue!)),
            DocKind.Float => FloatExample(node),
            DocKind.Boolean => new Ex(node.Json(), node.ScalarText(), false, JavaHash.Of(node.BooleanValue)),
            DocKind.Integer => new Ex(node.Json(), node.ScalarText(), false, JavaHash.OfInteger(node.IntegerValue)),
            _ => new Ex(node.Json(), node.ScalarText(), false, JavaHash.OfNode(node)),
        };
    }

    private static Ex FloatExample(Doc node)
    {
        if (!double.IsFinite(node.RealValue))
        {
            return new Ex(node.Json(), JavaDouble.ToString(node.RealValue), false, JavaHash.Of(node.RealValue));
        }

        var number = new BigDecimal(JavaDouble.ToString(node.RealValue));
        return new Ex(node.ExampleJson(), number.ToString(), false, JavaHash.Of(number));
    }

    /// <summary><c>getString</c>: any scalar as its text, none for a container or a null.</summary>
    private static string? GetString(Doc node, string name) =>
        node.Get(name) is { } value && value.Kind is DocKind.Text or DocKind.Boolean or DocKind.Integer or DocKind.Float
            ? value.ScalarText()
            : null;

    private Sw? Schema(Doc node)
    {
        ReadingLimits.Spend();
        if (!node.IsObject)
        {
            return null;
        }

        if (v31)
        {
            return Schema31(node);
        }

        var allOf = node.Get("allOf") is { IsArray: true } all ? all : null;
        var anyOf = node.Get("anyOf") is { IsArray: true } any ? any : null;
        var oneOf = node.Get("oneOf") is { IsArray: true } one ? one : null;
        Sw? schema = null;
        if (allOf is not null || anyOf is not null || oneOf is not null)
        {
            schema = new Sw(SwKind.Composed, false);
            schema.AllOf = allOf is null ? null : NonEmpty(Members(allOf));
            schema.AnyOf = anyOf is null ? null : NonEmpty(Members(anyOf));
            schema.OneOf = oneOf is null ? null : NonEmpty(Members(oneOf));
        }

        if (node.Get("items") is { } items && items.Kind is DocKind.Object or DocKind.Array)
        {
            schema = new Sw(SwKind.Array, false) { Type = "array" };
            if (items.IsObject)
            {
                schema.Items = Schema(items);
            }
        }

        object? additional = node.Get("additionalProperties") switch
        {
            { Kind: DocKind.Boolean } flag => flag.BooleanValue,
            { IsObject: true } declared => Schema(declared),
            _ => null,
        };
        if (additional is not null)
        {
            schema ??= additional is false ? new Sw(SwKind.Object, false) { Type = "object" } : new Sw(SwKind.Map, false) { Type = "object" };
            schema.AdditionalProperties = additional;
        }

        schema ??= Sw.Create(node.Get("type") is { IsText: true } type ? type.TextValue : null, node.Get("format") is { IsText: true } format ? format.TextValue : null);
        if (node.Get("$ref") is { IsText: true } reference)
        {
            schema.Ref = reference.TextValue;
            return schema;
        }

        if (node.Get("required") is { IsArray: true } required)
        {
            schema.SetRequired(required.Items.Where(item => item.IsText).Select(item => item.TextValue!));
        }

        schema.MultipleOf = Positive(BigDecimalOf(node.Get("multipleOf")));
        schema.Maximum = BigDecimalOf(node.Get("maximum"));
        schema.Minimum = BigDecimalOf(node.Get("minimum"));
        schema.ExclusiveMaximum = BooleanOf(node.Get("exclusiveMaximum"));
        schema.ExclusiveMinimum = BooleanOf(node.Get("exclusiveMinimum"));
        schema.MinLength = IntOf(node.Get("minLength"));
        schema.MaxLength = IntOf(node.Get("maxLength"));
        schema.Pattern = GetString(node, "pattern");
        Enumeration(schema, node);
        Properties(schema, node);
        if (!string.IsNullOrWhiteSpace(GetString(node, "format")))
        {
            schema.Format = GetString(node, "format");
        }

        schema.Nullable = BooleanOf(node.Get("nullable"));
        if (AnyExample(node.Get("example")) is { } example)
        {
            schema.SetExample(example);
        }

        if (schema.Type is null && !string.IsNullOrWhiteSpace(GetString(node, "type")))
        {
            schema.Type = GetString(node, "type");
        }

        InferTypeFromEnum(schema, node);
        return schema;
    }

    /// <summary>swagger-parser's <c>inferSchemaType</c>: a schema with an <c>enum</c> and no usable type takes the kind of its first non-null value.</summary>
    private static void InferTypeFromEnum(Sw schema, Doc node)
    {
        var untyped = schema.V31 ? schema.Types is null || schema.Types.Count == 0 : schema.Type is null;
        if (!untyped || node.Get("enum") is not { IsArray: true } values)
        {
            return;
        }

        var kind = values.Items.FirstOrDefault(item => item.Kind != DocKind.Null)?.Kind;
        var inferred = kind switch
        {
            DocKind.Integer or DocKind.Float => "number",
            DocKind.Boolean => "boolean",
            _ => "string",
        };
        if (schema.V31)
        {
            schema.Types = [inferred];
        }
        else
        {
            schema.Type = inferred;
        }
    }

    /// <summary>An empty combinator list adds no member in swagger-parser, so the schema has none.</summary>
    private static List<Sw>? NonEmpty(List<Sw> members) => members.Count == 0 ? null : members;

    private List<Sw> Members(Doc list) => [.. list.Items.Where(item => item.IsObject).Select(Schema).OfType<Sw>()];

    private Sw Schema31(Doc node)
    {
        var schema = new Sw(SwKind.Json, true);
        if (node.Get("$ref") is { IsText: true } reference)
        {
            schema.Ref = reference.TextValue;
            return schema;
        }

        schema.Types = node.Get("type") switch
        {
            { IsArray: true } many => [.. many.Items.Where(item => item.Kind is not (DocKind.Array or DocKind.Object or DocKind.Null)).Select(item => item.ScalarText())],
            { Kind: not (DocKind.Object or DocKind.Null) } single => [single.ScalarText()],
            _ => null,
        };
        if (node.Get("required") is { IsArray: true } required)
        {
            schema.SetRequired(required.Items.Where(item => item.IsText).Select(item => item.TextValue!));
        }

        if (node.Get("items") is { IsObject: true } items)
        {
            schema.Items = Schema31(items);
        }

        schema.MultipleOf = Positive(BigDecimalOf(node.Get("multipleOf")));
        schema.Maximum = BigDecimalOf(node.Get("maximum"));
        schema.Minimum = BigDecimalOf(node.Get("minimum"));
        schema.ExclusiveMaximumValue = node.Get("exclusiveMaximum") is { IsNumber: true } maximum ? BigDecimalOf(maximum) : null;
        schema.ExclusiveMinimumValue = node.Get("exclusiveMinimum") is { IsNumber: true } minimum ? BigDecimalOf(minimum) : null;
        schema.MinLength = IntOf(node.Get("minLength"));
        schema.MaxLength = IntOf(node.Get("maxLength"));
        schema.Pattern = GetString(node, "pattern");
        Enumeration(schema, node);
        Properties(schema, node);
        if (!string.IsNullOrWhiteSpace(GetString(node, "format")))
        {
            schema.Format = GetString(node, "format");
        }

        if (AnyExample(node.Get("example")) is { } example)
        {
            schema.SetExample(example);
        }

        InferTypeFromEnum(schema, node);
        return schema;
    }

    private static void Enumeration(Sw schema, Doc node)
    {
        if (node.Get("enum") is not { IsArray: true } values)
        {
            return;
        }

        foreach (var item in values.Items)
        {
            schema.AddEnumItem(item.Kind switch
            {
                DocKind.Null => null,
                DocKind.Text => new Ex(SwCasts.Quoted(item.TextValue!), item.TextValue!, true, JavaHash.Of(item.TextValue!)),
                _ => new Ex(item.Json(), item.ScalarText(), false, JavaHash.OfNode(item)),
            });
        }
    }

    private void Properties(Sw schema, Doc node)
    {
        if (node.Get("properties") is not { IsObject: true } properties)
        {
            return;
        }

        var declared = new OrderedDictionary<string, Sw>(StringComparer.Ordinal);
        foreach (var property in properties.Fields.Where(property => property.Value.IsObject))
        {
            if (Schema(property.Value) is { } read)
            {
                declared[property.Key] = read;
            }
        }

        if (declared.Count > 0)
        {
            schema.Properties = declared;
        }
    }

    /// <summary><c>getBigDecimal</c>: an integer, or a fraction as <c>BigDecimal.valueOf(double)</c>.</summary>
    private static BigDecimal? BigDecimalOf(Doc? node)
    {
        if (node is null)
        {
            return null;
        }

        return node.Kind switch
        {
            DocKind.Integer => new BigDecimal(node.IntegerValue, 0),
            DocKind.Float when double.IsFinite(node.RealValue) => new BigDecimal(JavaDouble.ToString(node.RealValue)),
            DocKind.Float => null,
            _ => null,
        };
    }

    private static BigDecimal? Positive(BigDecimal? value) => value is { } number && number.CompareTo(BigDecimal.Zero) > 0 ? number : null;

    private static bool? BooleanOf(Doc? node) => node is { Kind: DocKind.Boolean } ? node.BooleanValue : null;

    private static int? IntOf(Doc? node) =>
        node is { Kind: DocKind.Integer } && node.IntegerValue >= int.MinValue && node.IntegerValue <= int.MaxValue ? (int)node.IntegerValue : null;
}
