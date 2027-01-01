using System.Text.Json;
using System.Text.Json.Nodes;
using Foundry.Domain.Proposal;
using Json.Schema;
using Microsoft.OpenApi;

namespace Foundry.Infrastructure.Checks;

/// <summary>
/// The check of E1.10 that compares each body of the APIExamples files with the schema the contract gives it, as Microcks'
/// <c>OPEN_API_SCHEMA</c> test does: the response body of a JSON media type against the response of its status
/// (<see cref="ValueSchema"/>), the request body against the request's when the operation takes a JSON media type. An example whose bodies the schemas refuse is one
/// <c>BodyOffContract</c> finding, at <c>&lt;operation&gt; &lt;example&gt;</c>, listing the fields refused: a missing
/// required one by its path (<c>customerId</c>, <c>openClaims[0].type</c>), any other where it sits, a request body's
/// prefixed <c>request.</c>, a whole body <c>body</c>. The finding only flags: what leaves still leaves, and says what remains
/// to complete. A body the contract gives no schema, or whose schema the validator cannot evaluate, is not judged; without
/// contract, nothing is (the contract checks already say so).
/// </summary>
internal static class BodyConformance
{
    private const string Required = "required";
    private const string Request = "request";
    private const string Response = "response";

    internal static CheckResult Check(OpenApiDocument? document, IReadOnlyList<ApiExamplesFile> files)
    {
        if (document is null)
        {
            return CheckResult.Passed(DeliveryCheck.BodiesConform);
        }

        var schemas = new ContractSchemas(document);
        return new CheckResult(DeliveryCheck.BodiesConform, [.. files
            .SelectMany(file => Examples(file.Tree))
            .Select(example => Finding(document, schemas, example.Operation, example.Name, example.Exchange))
            .OfType<CheckFinding>()]);
    }

    /// <summary>The examples of a file, each with its operation and its name.</summary>
    internal static IEnumerable<(string Operation, string Name, JsonObject Exchange)> Examples(JsonObject? tree) =>
        (tree?["operations"] as JsonObject ?? [])
            .SelectMany(operation => (operation.Value as JsonObject ?? [])
                .Where(example => example.Value is JsonObject)
                .Select(example => (operation.Key, example.Key, (JsonObject)example.Value!)));

    private static CheckFinding? Finding(OpenApiDocument document, ContractSchemas schemas, string operation, string name, JsonObject exchange)
    {
        var status = (exchange[Response]?["status"] as JsonValue)?.ToString();
        var fields = (TakesJson(document, operation) ? Refused(document, schemas, operation, Request, exchange, status) : [])
            .Select(field => Request + "." + field.Place)
            .Concat(JsonMedia(exchange) ? Refused(document, schemas, operation, Response, exchange, status).Select(field => field.Place) : [])
            .ToList();
        return fields.Count == 0 ? null : new CheckFinding(FindingReason.BodyOffContract, operation + " " + name, string.Join(", ", fields));
    }

    /// <summary>Whether the example's response is of a JSON media type (<c>application/json</c>, <c>application/problem+json</c>).</summary>
    private static bool JsonMedia(JsonObject exchange) =>
        (exchange[Response]?["mediaType"] as JsonValue)?.ToString() is { } media && Json(media);

    /// <summary>Whether the operation's request body takes a JSON media type: a form or a file is not judged.</summary>
    private static bool TakesJson(OpenApiDocument document, string operation) => ValueSchema.RequestMediaTypes(document, operation).Any(Json);

    private static bool Json(string media) =>
        media.EndsWith("/json", StringComparison.OrdinalIgnoreCase) || media.EndsWith("+json", StringComparison.OrdinalIgnoreCase);

    /// <summary>The fields the schemas of that operation refuse in the bodies of an exchange, those of the request prefixed <c>request.</c>.</summary>
    internal static IEnumerable<RefusedField> Refused(OpenApiDocument document, ContractSchemas schemas, string operation, JsonObject exchange) =>
        Refused(document, schemas, operation, Request, exchange, null).Select(field => new RefusedField(Request + "." + field.Place, false))
            .Concat(Refused(document, schemas, operation, Response, exchange, null));

    /// <summary>The fields the schema of the request body of that operation refuses in this value.</summary>
    internal static IEnumerable<string> RefusedRequest(OpenApiDocument document, ContractSchemas schemas, string operation, JsonNode? body) =>
        Refused(document, schemas, operation, Request, new JsonObject { [Request] = new JsonObject { ["body"] = body?.DeepClone() } }, null).Select(field => field.Place);

    /// <summary>The fields the schema of one side's body refuses, none when that side has no body or the contract no schema for it.</summary>
    private static IEnumerable<RefusedField> Refused(OpenApiDocument document, ContractSchemas schemas, string operation, string side, JsonObject exchange, string? status)
    {
        var place = ValuePlace.Of(side + ".body")!;
        var body = exchange[side] as JsonObject;
        if (body is null || !body.ContainsKey("body") || ValueSchema.Root(document, operation, place, status) is not { } root)
        {
            return [];
        }

        var value = body["body"];
        try
        {
            var schema = schemas.Of(root.Schema);
            return schema.Violations(value).SelectMany(error => Fields(schema, error, place, value)).Distinct();
        }
        catch (Exception unevaluable) when (unevaluable is RefResolutionException or JsonSchemaException or ArgumentException or JsonException)
        {
            return [];
        }
    }

    private static IEnumerable<RefusedField> Fields(ContractSchema schema, SchemaError error, ValuePlace place, JsonNode? value)
    {
        var at = place.Below(error.InstanceLocation, value);
        return error.Keyword == Required
            ? schema.Missing(error, value).Select(name => new RefusedField(at.Length == 0 ? name : at + "." + name, true))
            : [new RefusedField(at.Length == 0 ? "body" : at, false)];
    }
}

/// <summary>A field a schema refuses, where it sits, and whether that is because the answer lacks it.</summary>
internal sealed record RefusedField(string Place, bool IsLacking);
