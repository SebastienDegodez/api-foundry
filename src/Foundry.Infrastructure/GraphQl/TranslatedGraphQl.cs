using System.Text.Json.Nodes;
using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.OpenApi;
using Foundry.Infrastructure.Yaml;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.GraphQl;

/// <summary>
/// The queries and the mutations of a GraphQL schema, each told as an operation of an OpenAPI 3.1 document: the reader, the checks
/// and the editor of the REST examples then work on it as they are, no second engine. The document of the <see cref="Design"/> gives
/// the arguments as the body of a request and the answer as the body of a response, unrolled; the one of the <see cref="Checks"/> gives
/// the call as it is sent, <c>query</c> and <c>variables</c>, and its answer under <c>data</c>. An operation Microcks does not serve is in
/// neither, and says why.
/// </summary>
internal sealed class TranslatedGraphQl
{
    /// <summary>The most levels of types an answer unrolls, and the most parts it holds beyond its first level.</summary>
    private const int Levels = 5;
    private const int PartsOfOne = 200;

    /// <summary>The most parts the operations of one schema unroll, shared between them as they come: those past it get no example.</summary>
    private const int PartsOfAll = 40_000;

    /// <summary>The most parts one operation holds: no person reads an answer of more fields.</summary>
    private const int PartsOfOperation = 1_000;

    /// <summary>The parts of one document of the design: many more is a text the reader refuses.</summary>
    private const int PartsOfDocument = 5_000;

    /// <summary>The characters each operation takes at least in the document of the checks: a schema of too many is refused before it is unrolled.</summary>
    private const int LeastOfOperation = 300;

    private readonly ContractGraphQl schema;
    private readonly GraphQlTypes types;
    private readonly List<TranslatedCall> calls = [];
    private readonly Dictionary<OperationKey, string> requests;
    private int left = PartsOfAll;
    private int awaiting;

    private TranslatedGraphQl(ContractGraphQl schema, GraphQlHeading? heading)
    {
        this.schema = schema;
        Heading = heading;
        types = new GraphQlTypes(schema);
        var fields = schema.Roots.SelectMany(root => (types.Named(root.Type)?.Fields ?? []).Select(field => (root, field))).ToList();
        RefuseBeyond((long)fields.Count * LeastOfOperation <= ReadingLimits.Characters);
        awaiting = fields.Count(call => Unserved(call.root) is null);
        foreach (var (root, field) in fields)
        {
            calls.Add(Call(root, field, "/q" + calls.Count));
        }

        requests = calls.Where(call => call.Request is not null).ToDictionary(call => call.Query.Key, call => call.Request!);
        Checks = Checked();
        RefuseBeyond(Checks is null || ContractGuard.IsWithinLimits(Checks));
    }

    /// <summary>The name and the version of the API; none when the schema does not say them.</summary>
    internal GraphQlHeading? Heading { get; }

    /// <summary>The operations, in the order of the schema: the queries, the mutations, then the subscriptions.</summary>
    internal IReadOnlyList<TranslatedCall> Calls => calls;

    /// <summary>The document the examples are held against; none when Microcks serves no operation of the schema.</summary>
    internal string? Checks { get; }

    /// <summary>
    /// The schema this text is; none when it is no GraphQL schema. One whose examples the checks could not be held against is refused with
    /// <see cref="GraphQlSchemaTooLargeException"/>, whoever reads it: nothing is generated that could not be delivered.
    /// </summary>
    internal static TranslatedGraphQl? Of(string content)
    {
        try
        {
            return new TranslatedGraphQl(new GraphQlSchemaDescriptions().Schema(content), GraphQlHeading.Of(content));
        }
        catch (ContractNotReadableException refused) when (refused.Reason == ContractNotReadableReason.TooLarge && GraphQlHeading.Of(content) is not null)
        {
            throw new GraphQlSchemaTooLargeException(ReadingLimits.Characters);
        }
        catch (ContractNotReadableException)
        {
            return null;
        }
    }

    internal static bool IsWrittenIn(string content)
    {
        try
        {
            return new GraphQlSchemaDescriptions().Schema(content) is not null;
        }
        catch (ContractNotReadableException)
        {
            return false;
        }
    }

    /// <summary>The types an answer is made of, for whoever reads one: the objects, and the interfaces and unions with the objects they stand for.</summary>
    internal AnswerTypes AnswerTypes() => new(schema.Types.Where(type => type.Kind == DescribedGraphQlKind.Output || GraphQlTypes.IsAbstract(type)).ToDictionary(
        type => type.Name,
        type => new AnswerType(
            [.. type.Kind == DescribedGraphQlKind.Output ? [type.Name] : types.Members(type).Select(member => member.Name)],
            type.Fields.ToDictionary(field => field.Name, field => Innermost(GraphQlTypeName.Of(field.Type)), StringComparer.Ordinal)),
        StringComparer.Ordinal));

    private static string Innermost(GraphQlTypeName type) => type.Item is { } item ? Innermost(item) : type.Name;

    private static ExampleValue? Default(DescribedGraphQlField argument) =>
        argument.Default is { } written && GraphQlDefault.Of(GraphQlTypeName.Of(argument.Type), written) is { } value ? new ExampleValue(value.ToJsonString()) : null;

    /// <summary>The operation of the documents that stands for that query or mutation; none when it has none.</summary>
    internal string? RequestOf(OperationKey key) => requests.GetValueOrDefault(key);

    /// <summary>The documents the examples are designed from, each of some of the operations; none when Microcks serves no operation of the schema.</summary>
    internal IEnumerable<string> Designs()
    {
        var parts = 0;
        return calls.Where(call => call.Path is not null).ToLookup(call => (parts += call.Parts) / PartsOfDocument).Select(some => Designed([.. some])).OfType<string>();
    }

    // As YAML, not as JSON: the escaped pairs JSON writes a character such as an emoji with are no YAML.
    private string? Designed(IReadOnlyList<TranslatedCall> some) =>
        JsonAsYaml.Parsed(Written(some, call => call.Designed!, new JsonObject(schema.Types.Where(type => type.Kind == DescribedGraphQlKind.Enumeration)
            .Select(type => KeyValuePair.Create(type.Name, (JsonNode?)new JsonObject { ["type"] = "string", ["enum"] = GraphQlWalk.Names(type.Names.Select(value => value.Name)) }))))) is YamlMappingNode written
            ? ContractGuard.Written(written)
            : null;

    private static void RefuseBeyond(bool isWithinLimits)
    {
        if (!isWithinLimits)
        {
            throw new GraphQlSchemaTooLargeException(ReadingLimits.Characters);
        }
    }

    private string? Checked()
    {
        var components = new GraphQlComponents(types);
        var served = calls.Where(call => call.Path is not null).ToList();
        var operations = served.ToDictionary(call => call.Path!, call => Checked(call.Field, components), StringComparer.Ordinal);
        return served.Count == 0 ? null : Written(served, call => operations[call.Path!], components.Complete());
    }

    private TranslatedCall Call(DescribedGraphQlRoot root, DescribedGraphQlField field, string path)
    {
        var signature = new GraphQlSignature(new OperationKey(root.Verb.ToString().ToUpperInvariant() + " " + field.Name),
            [.. field.Arguments.Select(argument => new GraphQlArgument(argument.Name, new GraphQlArgumentType(new DeclaredArgument(argument.Type, Default(argument)), GraphQlTypes.IsCompared(GraphQlTypeName.Of(argument.Type)))))]);
        if (Unserved(root) is { } reason)
        {
            return new TranslatedCall(signature, field) { Unserved = reason };
        }

        var before = left;
        var share = left / awaiting--;
        var (sent, _) = Deepest(share, walk => (field.Arguments.Select(argument => (Argument: argument, Schema: walk.Sent(argument))).Where(argument => argument.Schema is not null).ToList(), 0));
        var ((answer, asked), fragments) = Deepest(share - (before - left), walk => (walk.Answer(GraphQlTypeName.Of(field.Type)) ?? default, walk.Fragments));
        if (left < 0 || before - left > PartsOfOperation)
        {
            // One too wide takes no more than another could: those after it keep their examples.
            left = Math.Max(left, before - PartsOfOperation);
            return new TranslatedCall(signature, field) { Unserved = GapReason.TooManyExamples };
        }

        if (answer is null)
        {
            return new TranslatedCall(signature, field) { Unserved = GapReason.AnswerNotDescribed };
        }

        var named = asked.Length == 0;
        return new TranslatedCall(signature, field)
        {
            Path = path,
            Parts = before - left,
            Answer = new GraphQlAnswer(new GraphQlSelection(asked, fragments), named),
            Designed = Operation(
                field.Arguments.Count == 0 ? null : new JsonObject
                {
                    ["type"] = "object",
                    ["required"] = GraphQlWalk.Names(field.Arguments.Where(GraphQlWalk.IsRequired).Select(argument => argument.Name)),
                    ["properties"] = new JsonObject(sent.Select(argument => KeyValuePair.Create(argument.Argument.Name, (JsonNode?)argument.Schema))),
                },
                named ? One(field.Name, answer) : answer,
                MediaType.GraphQl.Value),
        };
    }

    /// <summary>Microcks serves the fields of the types named <c>Query</c> and <c>Mutation</c> alone.</summary>
    private static GapReason? Unserved(DescribedGraphQlRoot root) => root switch
    {
        { Verb: GraphQlVerb.Subscription } => GapReason.SubscriptionNotServed,
        _ when root.Type != root.Verb.ToString() => GapReason.RootRenamed,
        _ => null,
    };

    /// <summary>What a walk reads of the schema, as deep as it stays small and within its share; its first level whatever it holds, within what is left for the whole schema.</summary>
    private (TRead Read, TMore More) Deepest<TRead, TMore>(int share, Func<GraphQlWalk, (TRead Read, TMore More)> read)
    {
        for (var levels = Levels; levels > 1; levels--)
        {
            var walk = new GraphQlWalk(types, levels, Math.Min(PartsOfOne, share));
            var whole = read(walk);
            if (!walk.Exceeded)
            {
                left -= walk.Parts;
                return whole;
            }
        }

        var first = new GraphQlWalk(types, 1, left);
        var shallow = read(first);
        left -= first.Parts;
        return shallow;
    }

    private static JsonObject Checked(DescribedGraphQlField field, GraphQlComponents components)
    {
        var call = new JsonObject
        {
            ["type"] = "object",
            ["required"] = GraphQlWalk.Names(field.Arguments.Any(GraphQlWalk.IsRequired) ? ["query", "variables"] : ["query"]),
            ["properties"] = new JsonObject { ["query"] = new JsonObject { ["type"] = "string" }, ["variables"] = components.Sent(field.Arguments) },
        };
        return Operation(call, One("data", One(field.Name, components.Of(GraphQlTypeName.Of(field.Type)))), "application/json");
    }

    /// <summary>An object of this field alone.</summary>
    private static JsonObject One(string name, JsonObject schema) => new()
    {
        ["type"] = "object",
        ["required"] = new JsonArray(name),
        ["properties"] = new JsonObject { [name] = schema },
        ["additionalProperties"] = false,
    };

    private static JsonObject Operation(JsonObject? sent, JsonObject answer, string media)
    {
        var operation = new JsonObject
        {
            ["responses"] = new JsonObject { ["200"] = new JsonObject { ["description"] = "Answer", ["content"] = new JsonObject { [media] = new JsonObject { ["schema"] = answer } } } },
        };
        if (sent is not null)
        {
            operation["requestBody"] = new JsonObject { ["required"] = true, ["content"] = new JsonObject { ["application/json"] = new JsonObject { ["schema"] = sent } } };
        }

        return operation;
    }

    private string Written(IReadOnlyList<TranslatedCall> served, Func<TranslatedCall, JsonObject> operation, JsonObject components) =>
        new JsonObject
        {
            ["openapi"] = "3.1.0",
            ["info"] = new JsonObject { ["title"] = Heading?.Name ?? "graphql", ["version"] = Heading?.Version ?? "1" },
            ["paths"] = new JsonObject(served.Select(call => KeyValuePair.Create(call.Path!, (JsonNode?)new JsonObject { ["post"] = operation(call) }))),
            ["components"] = new JsonObject { ["schemas"] = components },
        }.ToJsonString();
}

/// <summary>An operation of the schema: an operation of the documents, or the reason it is none.</summary>
internal sealed record TranslatedCall(GraphQlSignature Query, DescribedGraphQlField Field)
{
    internal string? Path { get; init; }

    internal GraphQlAnswer? Answer { get; init; }

    internal JsonObject? Designed { get; init; }

    /// <summary>What it weighs in a document of the design.</summary>
    internal int Parts { get; init; }

    /// <summary>Why no example of it is designed.</summary>
    internal GapReason? Unserved { get; init; }

    /// <summary>The operation of the documents that stands for it; none when it has no example.</summary>
    internal string? Request => Path is null ? null : "POST " + Path;
}
