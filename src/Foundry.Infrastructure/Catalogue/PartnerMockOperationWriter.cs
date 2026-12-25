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

    /// <summary>The body of the response of this status as written, that of its class (<c>4XX</c>) or the default one; none.</summary>
    internal JsonObject? ResponseContent(string status) =>
        written["responses"] is JsonObject responses
        && (responses[status] ?? (status.Length == 0 ? null : responses[status[0] + "XX"] ?? responses[status[0] + "xx"]) ?? responses["default"]) is JsonObject response
            ? response["content"] as JsonObject
            : null;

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

    /// <summary>How the mock picks its answer, when the contract says it with one of these dispatchers and names nothing a partner may not read; else Microcks infers it.</summary>
    internal void Dispatch(IReadOnlyCollection<string> dispatchers)
    {
        var asked = declared?.Child("x-microcks-operation");
        if (asked?.Text("dispatcher") is { } dispatcher && dispatchers.Contains(dispatcher) && asked.Text("dispatcherRules") is { } rules && !Operation.Tells(rules))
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
            if (parameter.Text("in") is "path" or "query" or "header" or "cookie" && parameter.Text("name") is { Length: > 0 } name && !Operation.Masks.Cover(new FieldSpot(parameter.Text("in")!, name)))
            {
                kept[(parameter.Text("in")!, name)] = parameter;
            }
        }

        Parameters = [.. kept.Keys];
        return new JsonArray([.. kept.Select(parameter => (JsonNode)ParameterOf(parameter.Key.Place, parameter.Key.Name, parameter.Value))]);
    }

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
            content[type] = media.Child("schema") is { } schema ? new JsonObject { ["schema"] = schemas.Written(schema, Operation.Masks, place) } : new JsonObject();
        }

        return content;
    }
}
