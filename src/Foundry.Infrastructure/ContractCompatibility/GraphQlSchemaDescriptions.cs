using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.Contract;
using Foundry.Infrastructure.OpenApi;
using GraphQLParser;
using GraphQLParser.AST;
using GraphQLParser.Exceptions;

namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>
/// Reads a GraphQL schema with GraphQL-Parser (anti-corruption layer): each type once, its extensions merged, the object types of an
/// interface found by what they implement. A text too long or nested too deep is refused before it is walked, and so is a name no page
/// could show, which each place that names it would repeat.
/// </summary>
internal sealed class GraphQlSchemaDescriptions : IGraphQlDescriptions
{
    private const int LongestName = 500;

    private static readonly ParserOptions Options = new() { Ignore = IgnoreOptions.All, MaxDepth = ReadingLimits.Depth };

    public ContractGraphQl Schema(string content)
    {
        if (content.Length > ReadingLimits.Characters)
        {
            throw new ContractNotReadableException(ContractNotReadableReason.TooLarge);
        }

        try
        {
            return Described([.. Parser.Parse(content, Options).Definitions]);
        }
        catch (Exception unreadable) when (unreadable is GraphQLParserException or GraphQLSyntaxErrorException or GraphQLMaxDepthExceededException)
        {
            throw new ContractNotReadableException(unreadable);
        }
    }

    private static ContractGraphQl Described(List<ASTNode> definitions)
    {
        var parts = definitions.Select(Part).OfType<TypePart>().ToList();
        if (parts.Count == 0)
        {
            throw new ContractNotReadableException();
        }

        var holders = parts.SelectMany(part => part.Interfaces.Select(shared => (Shared: shared, Holder: part))).Where(held => held.Holder.Kind == DescribedGraphQlKind.Output)
            .ToLookup(held => held.Shared, held => held.Holder.Name, StringComparer.Ordinal);
        List<DescribedGraphQlType> types = [.. parts.GroupBy(part => part.Name, StringComparer.Ordinal).Select(same => Merged([.. same], holders[same.Key]))];
        return new ContractGraphQl(Roots(definitions, types), types);
    }

    /// <summary>The types a call starts from: those the schema names, else those named as GraphQL expects.</summary>
    private static List<DescribedGraphQlRoot> Roots(List<ASTNode> definitions, List<DescribedGraphQlType> types)
    {
        var named = definitions.SelectMany(definition => definition switch
        {
            GraphQLSchemaDefinition schema => schema.OperationTypes,
            GraphQLSchemaExtension extension => extension.OperationTypes ?? [],
            _ => [],
        }).Select(root => new DescribedGraphQlRoot(Verb(root.Operation), Name(root.Type!.Name))).ToList();
        var roots = definitions.OfType<GraphQLSchemaDefinition>().Any()
            ? named
            : [.. Enum.GetValues<GraphQlVerb>().Select(verb => new DescribedGraphQlRoot(verb, verb.ToString())).Where(root => types.Exists(type => type.Name == root.Type)), .. named];
        return [.. roots.OrderBy(root => root.Verb).DistinctBy(root => root.Verb)];
    }

    private static GraphQlVerb Verb(OperationType operation) => operation switch
    {
        OperationType.Mutation => GraphQlVerb.Mutation,
        OperationType.Subscription => GraphQlVerb.Subscription,
        _ => GraphQlVerb.Query,
    };

    private static TypePart? Part(ASTNode definition) => definition switch
    {
        GraphQLObjectTypeDefinition type => new(Name(type.Name), DescribedGraphQlKind.Output, Words(type.Description)) { Fields = Fields(type.Fields), Interfaces = Names(type.Interfaces?.Items) },
        GraphQLObjectTypeExtension type => new(Name(type.Name), DescribedGraphQlKind.Output, null) { Fields = Fields(type.Fields), Interfaces = Names(type.Interfaces?.Items) },
        GraphQLInterfaceTypeDefinition type => new(Name(type.Name), DescribedGraphQlKind.Interface, Words(type.Description)) { Fields = Fields(type.Fields), Interfaces = Names(type.Interfaces?.Items) },
        GraphQLInterfaceTypeExtension type => new(Name(type.Name), DescribedGraphQlKind.Interface, null) { Fields = Fields(type.Fields), Interfaces = Names(type.Interfaces?.Items) },
        GraphQLUnionTypeDefinition type => new(Name(type.Name), DescribedGraphQlKind.Union, Words(type.Description)) { Names = Members(type.Types) },
        GraphQLUnionTypeExtension type => new(Name(type.Name), DescribedGraphQlKind.Union, null) { Names = Members(type.Types) },
        GraphQLEnumTypeDefinition type => new(Name(type.Name), DescribedGraphQlKind.Enumeration, Words(type.Description)) { Names = Values(type.Values) },
        GraphQLEnumTypeExtension type => new(Name(type.Name), DescribedGraphQlKind.Enumeration, null) { Names = Values(type.Values) },
        GraphQLInputObjectTypeDefinition type => new(Name(type.Name), InputKind(type.Directives), Words(type.Description)) { Fields = Inputs(type.Fields?.Items) },
        GraphQLInputObjectTypeExtension type => new(Name(type.Name), InputKind(type.Directives), null) { Fields = Inputs(type.Fields?.Items) },
        GraphQLScalarTypeDefinition type => new(Name(type.Name), DescribedGraphQlKind.Scalar, Words(type.Description)),
        _ => null,
    };

    private static DescribedGraphQlKind InputKind(GraphQLDirectives? directives) =>
        Directive(directives, "oneOf") is null ? DescribedGraphQlKind.Input : DescribedGraphQlKind.OneOfInput;

    private static DescribedGraphQlType Merged(List<TypePart> parts, IEnumerable<string> holders)
    {
        var kind = parts.Exists(part => part.Kind == DescribedGraphQlKind.OneOfInput) ? DescribedGraphQlKind.OneOfInput : parts[0].Kind;
        return new DescribedGraphQlType(parts[0].Name, kind)
        {
            Description = parts.Select(part => part.Description).FirstOrDefault(description => description is not null),
            Fields = [.. parts.SelectMany(part => part.Fields).DistinctBy(field => field.Name)],
            Interfaces = [.. parts.SelectMany(part => part.Interfaces).Distinct(StringComparer.Ordinal)],
            Names = kind == DescribedGraphQlKind.Interface
                ? [.. holders.Distinct().Select(holder => new DescribedGraphQlName(holder, null))]
                : [.. parts.SelectMany(part => part.Names).DistinctBy(name => name.Name)],
        };
    }

    private static List<DescribedGraphQlField> Fields(GraphQLFieldsDefinition? fields) => [.. (fields?.Items ?? []).Select(field => new DescribedGraphQlField(Name(field.Name), Reference(field.Type))
    {
        Description = Words(field.Description),
        Deprecation = Deprecation(field.Directives),
        Arguments = Inputs(field.Arguments?.Items),
    })];

    private static List<DescribedGraphQlField> Inputs(List<GraphQLInputValueDefinition>? inputs) => [.. (inputs ?? []).Select(input => new DescribedGraphQlField(Name(input.Name), Reference(input.Type))
    {
        Description = Words(input.Description),
        Deprecation = Deprecation(input.Directives),
        Default = input.DefaultValue is { } value ? Written(value) : null,
        Rules = (Directive(input.Directives, "constraint")?.Arguments?.Items ?? []).DistinctBy(rule => rule.Name.Value.ToString()).ToDictionary(rule => Name(rule.Name), rule => Written(rule.Value)),
    }).Select(input => input with { ShownDefault = input.Default is { } value ? new Facet(FacetKind.Default, value).Shown() : null })];

    private static List<DescribedGraphQlName> Members(GraphQLUnionMemberTypes? members) => [.. Names(members?.Items).Select(member => new DescribedGraphQlName(member, null))];

    private static List<DescribedGraphQlName> Values(GraphQLEnumValuesDefinition? values) =>
        [.. (values?.Items ?? []).Select(value => new DescribedGraphQlName(Name(value.Name), Deprecation(value.Directives)) { Description = Words(value.Description) })];

    private static List<string> Names(List<GraphQLNamedType>? types) => [.. (types ?? []).Select(type => Name(type.Name))];

    /// <summary>Why a part is deprecated: the reason it gives, empty when it gives none; none unless it is.</summary>
    private static string? Deprecation(GraphQLDirectives? directives) => Directive(directives, "deprecated") is { } deprecated
        ? deprecated.Arguments?.Items.Where(argument => argument.Name.Value == "reason").Select(argument => argument.Value).OfType<GraphQLStringValue>().FirstOrDefault()?.Value.ToString() ?? string.Empty
        : null;

    private static GraphQLDirective? Directive(GraphQLDirectives? directives, string name) => directives?.Items.Find(directive => directive.Name.Value == name);

    private static string? Words(GraphQLDescription? description) => description?.Value.ToString() is { } text && !string.IsNullOrWhiteSpace(text) ? text.Trim() : null;

    /// <summary>The type as the schema writes it, without a space (<c>[Film!]!</c>).</summary>
    private static string Reference(GraphQLType type) => type switch
    {
        GraphQLNonNullType required => Reference(required.Type) + "!",
        GraphQLListType list => "[" + Reference(list.Type) + "]",
        GraphQLNamedType named => Name(named.Name),
        _ => throw new ContractNotReadableException(),
    };

    /// <summary>A value as GraphQL writes it, its texts as JSON does, which GraphQL reads too.</summary>
    private static string Written(GraphQLValue value) => value switch
    {
        GraphQLStringValue text => "\"" + JavaScriptEncoder.UnsafeRelaxedJsonEscaping.Encode(text.Value.ToString()) + "\"",
        GraphQLListValue list => "[" + string.Join(", ", (list.Values ?? []).Select(Written)) + "]",
        GraphQLObjectValue fields => "{" + string.Join(", ", (fields.Fields ?? []).Select(field => Name(field.Name) + ": " + Written(field.Value))) + "}",
        GraphQLEnumValue name => Name(name.Name),
        GraphQLNullValue => "null",
        IHasValueNode scalar => scalar.Value.ToString(),
        _ => throw new ContractNotReadableException(),
    };

    /// <summary>A value GraphQL writes, as the one it stands for in JSON; none for a text that is no value.</summary>
    internal static JsonNode? Json(string value)
    {
        try
        {
            return Json(Parser.Parse<GraphQLValue>(value, Options));
        }
        catch (Exception unreadable) when (unreadable is GraphQLParserException or GraphQLSyntaxErrorException or GraphQLMaxDepthExceededException or JsonException)
        {
            return null;
        }
    }

    private static JsonNode? Json(GraphQLValue value) => value switch
    {
        GraphQLListValue list => new JsonArray([.. (list.Values ?? []).Select(Json)]),
        GraphQLObjectValue fields => new JsonObject((fields.Fields ?? []).DistinctBy(field => field.Name.Value.ToString()).Select(field => KeyValuePair.Create(Name(field.Name), Json(field.Value)))),
        GraphQLEnumValue name => JsonValue.Create(Name(name.Name)),
        GraphQLStringValue text => JsonValue.Create(text.Value.ToString()),
        _ => JsonNode.Parse(Written(value)),
    };

    /// <summary>The same value, the fields of each of its objects by name: their order says nothing.</summary>
    internal static string WithoutOrder(string value) => value.Contains('{', StringComparison.Ordinal) ? Written(Ordered(Parser.Parse<GraphQLValue>(value, Options))) : value;

    private static GraphQLValue Ordered(GraphQLValue value)
    {
        if (value is GraphQLListValue { Values: { } items })
        {
            items.ForEach(item => Ordered(item));
        }

        if (value is GraphQLObjectValue { Fields: { } fields })
        {
            fields.ForEach(field => Ordered(field.Value));
            fields.Sort((one, other) => string.CompareOrdinal(one.Name.Value.ToString(), other.Name.Value.ToString()));
        }

        return value;
    }

    private static string Name(GraphQLName name) => name.Value.Length <= LongestName
        ? name.Value.ToString()
        : throw new ContractNotReadableException(ContractNotReadableReason.TooLarge);

    /// <summary>A definition or an extension of a type.</summary>
    private sealed record TypePart(string Name, DescribedGraphQlKind Kind, string? Description)
    {
        public List<DescribedGraphQlField> Fields { get; init; } = [];

        public List<DescribedGraphQlName> Names { get; init; } = [];

        /// <summary>The interfaces it implements.</summary>
        public List<string> Interfaces { get; init; } = [];
    }
}
