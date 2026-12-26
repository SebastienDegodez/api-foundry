using System.Text.Json.Nodes;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// An operation of the contract of a mock (FR-604): its <c>operationId</c>, its parameters, the shape of its body and of those
/// of its responses, without what its masks hide. The masks of a body are those of its first media type, as the pages list its
/// fields; they hide the same fields of the others.
/// </summary>
internal sealed class PartnerMockOperationWriter
{
    private const string Body = "body";
    private const string ContentKey = "content";
    private const string ResponsesKey = "responses";
    private const string ParametersKey = "parameters";
    private const string RequiredKey = "required";
    private const string SchemaKey = "schema";

    private readonly ContractNode root;
    private readonly PartnerMockSchemas schemas;
    private readonly ContractNode? item;
    private readonly ContractNode? declared;
    private readonly JsonObject written = [];

    internal PartnerMockOperationWriter(ContractNode root, PartnerMockSchemas schemas, PartnerMockOperation operation)
    {
        this.root = root;
        this.schemas = schemas;
        Operation = operation;
        var key = operation.Key.Value.Split(' ', 2);
        Method = key[0].ToLowerInvariant();
        Path = key[^1];
        item = root.Child("paths")?.Child(Path);
        declared = item?.Child(Method);
    }

    internal PartnerMockOperation Operation { get; }

    internal string Method { get; }

    internal string Path { get; }

    internal bool IsInTheContract => declared is { IsMapping: true };

    /// <summary>The parameters written, by their place and their name.</summary>
    internal IReadOnlyList<(string Place, string Name)> Parameters { get; private set; } = [];

    /// <summary>The body of its request as written; none.</summary>
    internal JsonObject? RequestContent => written["requestBody"]?[ContentKey] as JsonObject;

    /// <summary>
    /// The response an answer of this status is described by: its own, else the one of its hundred (<c>4XX</c>), else the default
    /// one, by the place its masks name it and with its body as written; none. The masks of any other response say nothing of it.
    /// </summary>
    internal (string Place, JsonObject? Content) ResponseTaken(string status)
    {
        var responses = written[ResponsesKey] as JsonObject ?? [];
        var taken = ((string[])[status, ClassOf(status) + "XX", ClassOf(status) + "xx"]).FirstOrDefault(responses.ContainsKey) ?? "default";
        return (MaskableField.PlaceOf(taken), responses[taken]?[ContentKey] as JsonObject);
    }

    private static string ClassOf(string status) => string.Concat(status.Take(1));

    internal JsonObject Written()
    {
        if (declared!.Text("operationId") is { } id)
        {
            written["operationId"] = id;
        }

        if (ParametersOf() is { Count: > 0 } parameters)
        {
            written[ParametersKey] = parameters;
        }

        if (root.Resolved(declared.Child("requestBody"), "requestBodies") is { } body)
        {
            var request = new JsonObject { [ContentKey] = ContentOf(body, Body) };
            written["requestBody"] = request;
            if (body.Text(RequiredKey) == "true")
            {
                request[RequiredKey] = true;
            }
        }

        written[ResponsesKey] = ResponsesOf();
        return written;
    }

    /// <summary>
    /// How the mock picks its answer, when the contract says it with one of these dispatchers, names nothing a partner may not
    /// read, and no part of the request is masked: the rule may read that part, and say its values. Else Microcks infers it.
    /// </summary>
    internal void Dispatch(IReadOnlyCollection<string> dispatchers)
    {
        var asked = declared?.Child("x-microcks-operation");
        if (asked?.Text("dispatcher") is { } dispatcher && dispatchers.Contains(dispatcher) && asked.Text("dispatcherRules") is { } rules && !Operation.Tells(rules) && !Operation.Masks.HideInRequests())
        {
            written["x-microcks-operation"] = new JsonObject { ["dispatcher"] = dispatcher, ["dispatcherRules"] = rules };
        }
    }

    /// <summary>The parameters of the path item then those of the operation, one per place and name, the operation's last.</summary>
    private JsonArray ParametersOf()
    {
        var kept = new OrderedDictionary<(string Place, string Name), ContractNode>();
        foreach (var parameter in (item!.Child(ParametersKey)?.Items() ?? []).Concat(declared!.Child(ParametersKey)?.Items() ?? []).Select(parameter => root.Resolved(parameter, ParametersKey)).OfType<ContractNode>())
        {
            if (parameter.Text("in") is not ("path" or "query" or "header" or "cookie") || parameter.Text("name") is not { Length: > 0 } name)
            {
                continue;
            }

            if (IsHidden(parameter.Text("in")!, name))
            {
                schemas.Hide(parameter);
            }
            else
            {
                kept[(parameter.Text("in")!, name)] = parameter;
            }
        }

        Parameters = [.. kept.Keys];
        return new JsonArray([.. kept.Select(parameter => (JsonNode)ParameterOf(parameter.Key.Place, parameter.Key.Name, parameter.Value))]);
    }

    /// <summary>Whether this parameter is masked: a header whatever its case, and the header that carries every cookie once one is.</summary>
    private bool IsHidden(string place, string name) => Operation.Masks.Select(mask => mask.Part).OfType<MaskedField>().Select(part => part.Field).Any(hidden =>
        hidden == new FieldSpot(place, name)
        || (place == "header" && (IsHeader(hidden, name) || (hidden.Place == "cookie" && name.Equals("cookie", StringComparison.OrdinalIgnoreCase)))));

    private static bool IsHeader(FieldSpot hidden, string name) => hidden.Place == "header" && hidden.Path.Equals(name, StringComparison.OrdinalIgnoreCase);

    private JsonObject ParameterOf(string place, string name, ContractNode parameter)
    {
        var schema = parameter.Child(SchemaKey) ?? parameter.Child(ContentKey)?.Entries().Select(media => media.Value.Child(SchemaKey)).FirstOrDefault();
        var kept = new JsonObject { ["name"] = name, ["in"] = place };
        if (place == "path" || parameter.Text(RequiredKey) == "true")
        {
            kept[RequiredKey] = true;
        }

        kept[SchemaKey] = schemas.Written(schema, PartnerMasks.None, place, Holder(place + " " + name));
        return kept;
    }

    /// <summary>This place in words, for what is named by it: <c>refunds.create response 201</c>.</summary>
    private string Holder(string place) => schemas.Names.OperationIn(declared!.Text("operationId"), Method + " " + Path) + " " + place;

    private JsonObject ResponsesOf()
    {
        var responses = new JsonObject();
        foreach (var (status, response) in declared!.Child(ResponsesKey)?.Entries() ?? [])
        {
            if (!status.StartsWith("x-", StringComparison.Ordinal))
            {
                var kept = new JsonObject { ["description"] = status };
                responses[status] = kept;
                if (ContentOf(root.Resolved(response, ResponsesKey), MaskableField.PlaceOf(status)) is { Count: > 0 } content)
                {
                    kept[ContentKey] = content;
                }
            }
        }

        return responses.Count > 0 ? responses : new JsonObject { ["default"] = new JsonObject { ["description"] = "default" } };
    }

    private JsonObject ContentOf(ContractNode? holder, string place)
    {
        var content = new JsonObject();
        foreach (var (type, media) in holder?.Child(ContentKey)?.Entries() ?? [])
        {
            // A media type under its own name takes the place of one that was given it.
            if (schemas.NameOf(type) is { } name && (name == type || !content.ContainsKey(name)))
            {
                content[name] = media.Child(SchemaKey) is { } schema ? new JsonObject { [SchemaKey] = schemas.Written(schema, Operation.Masks, place, Holder(place)) } : new JsonObject();
            }
        }

        return content;
    }
}
