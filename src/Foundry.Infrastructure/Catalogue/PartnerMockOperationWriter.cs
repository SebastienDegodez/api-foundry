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
        var key = operation.Key.Value;
        var space = key.IndexOf(' ', StringComparison.Ordinal);
        Method = key[..Math.Max(space, 0)].ToLowerInvariant();
        Path = key[(space + 1)..];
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
    internal JsonObject? RequestContent => written["requestBody"]?["content"] as JsonObject;

    /// <summary>
    /// The response an answer of this status is described by: its own, else the one of its hundred (<c>4XX</c>), else the default
    /// one, by the place its masks name it and with its body as written; none. The masks of any other response say nothing of it.
    /// </summary>
    internal (string Place, JsonObject? Content) ResponseTaken(string status)
    {
        var responses = written["responses"] as JsonObject ?? [];
        var taken = ((string[])[status, ClassOf(status) + "XX", ClassOf(status) + "xx"]).FirstOrDefault(responses.ContainsKey) ?? "default";
        return (MaskableField.PlaceOf(taken), responses[taken]?["content"] as JsonObject);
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
            written["parameters"] = parameters;
        }

        if (root.Resolved(declared.Child("requestBody"), "requestBodies") is { } body)
        {
            var request = new JsonObject { ["content"] = ContentOf(body, Body) };
            written["requestBody"] = request;
            if (body.Text("required") == "true")
            {
                request["required"] = true;
            }
        }

        written["responses"] = ResponsesOf();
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
        foreach (var parameter in (item!.Child("parameters")?.Items() ?? []).Concat(declared!.Child("parameters")?.Items() ?? []).Select(parameter => root.Resolved(parameter, "parameters")).OfType<ContractNode>())
        {
            if (parameter.Text("in") is "path" or "query" or "header" or "cookie" && parameter.Text("name") is { Length: > 0 } name && !IsHidden(parameter.Text("in")!, name))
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
        var schema = parameter.Child("schema") ?? parameter.Child("content")?.Entries().Select(media => media.Value.Child("schema")).FirstOrDefault();
        var kept = new JsonObject { ["name"] = name, ["in"] = place };
        if (place == "path" || parameter.Text("required") == "true")
        {
            kept["required"] = true;
        }

        kept["schema"] = schemas.Written(schema, PartnerMasks.None, place);
        return kept;
    }

    private JsonObject ResponsesOf()
    {
        var responses = new JsonObject();
        foreach (var (status, response) in declared!.Child("responses")?.Entries() ?? [])
        {
            if (!status.StartsWith("x-", StringComparison.Ordinal))
            {
                var kept = new JsonObject { ["description"] = status };
                responses[status] = kept;
                if (ContentOf(root.Resolved(response, "responses"), MaskableField.PlaceOf(status)) is { Count: > 0 } content)
                {
                    kept["content"] = content;
                }
            }
        }

        return responses.Count > 0 ? responses : new JsonObject { ["default"] = new JsonObject { ["description"] = "default" } };
    }

    private JsonObject ContentOf(ContractNode? holder, string place)
    {
        var content = new JsonObject();
        foreach (var (type, media) in holder?.Child("content")?.Entries() ?? [])
        {
            // A media type under its own name takes the place of one that was given it.
            if (schemas.NameOf(type) is { } name && (name == type || !content.ContainsKey(name)))
            {
                content[name] = media.Child("schema") is { } schema ? new JsonObject { ["schema"] = schemas.Written(schema, Operation.Masks, place) } : new JsonObject();
            }
        }

        return content;
    }
}
