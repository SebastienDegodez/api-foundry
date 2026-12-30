using System.Text.Json;
using System.Text.Json.Nodes;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Infrastructure.AsyncApi;
using Foundry.Infrastructure.ExampleCorrection;
using Foundry.Infrastructure.Yaml;
using Json.Schema;
using Microsoft.OpenApi;

namespace Foundry.Infrastructure.Checks;

/// <summary>
/// The messages of the APIExamples files, as the mock sends them. What Microcks would not send as it is written
/// (<see cref="MessageSending"/>) fails, whoever wrote it: the generation, a correction or the AI. The content of each message is held
/// against the schema the contract gives it, as <see cref="BodyConformance"/> does for a request, whose rules it applies, and each of its headers as
/// the text it is sent as: the contract is read as the requests its messages are told as (<see cref="TranslatedEvents"/>). The fields refused are told as
/// those of the message (<c>payload.amount</c>, <c>headers.trace</c>).
/// </summary>
internal static class EventBodies
{
    private const string Payload = "payload";
    private const string Headers = "headers";
    private const string Body = "body";

    internal static CheckResult Check(TranslatedEvents events, OpenApiDocument? document, IReadOnlyList<ApiExamplesFile> files)
    {
        var examples = files.SelectMany(file => BodyConformance.Examples(file.Tree))
            .Where(example => example.Exchange["eventMessage"] is JsonObject)
            .Select(example => (example.Operation, example.Name, Message: (JsonObject)example.Exchange["eventMessage"]!)).ToList();
        var schemas = document is null ? null : new ContractSchemas(document);
        return new CheckResult(DeliveryCheck.BodiesConform, [.. examples
            .SelectMany(example => new[]
            {
                Finding(FindingReason.NotSentAsWritten, example, SentOtherwise(example.Message)),
                Finding(FindingReason.BodyOffContract, example, Refused(example)),
            })
            .OfType<CheckFinding>()]);

        IEnumerable<string> Refused((string Operation, string Name, JsonObject Message) example) =>
            schemas is not null && events.MessageOf(example.Operation, example.Name)?.Request is { } request
                ? RefusedContent(document!, schemas, request, example.Message).Concat(RefusedHeaders(document!, schemas, request, HeadersOf(example.Message)))
                : [];
    }

    private static IEnumerable<string> SentOtherwise(JsonObject message) =>
        (message[Payload] is { } payload && MessageSending.OfContent(payload.ToJsonString()) is not null ? [Payload] : Enumerable.Empty<string>())
            .Concat(HeadersOf(message).Where(header => MessageSending.OfHeader(header.Value) is not null).Select(header => Headers + "." + header.Key));

    private static IEnumerable<string> RefusedContent(OpenApiDocument document, ContractSchemas schemas, string request, JsonObject message) =>
        message.TryGetPropertyValue(Payload, out var payload)
            ? BodyConformance.RefusedRequest(document, schemas, request, MessagePayload.Read(payload)).Select(field => field == Body ? Payload : Payload + "." + field)
            : [];

    /// <summary>The headers their schema refuses, and those each message holds and this one lacks.</summary>
    private static IEnumerable<string> RefusedHeaders(OpenApiDocument document, ContractSchemas schemas, string request, Dictionary<string, string> sent) =>
        ValueSchema.Headers(document, request)
            .Where(header => sent.TryGetValue(header.Name, out var value) ? !Accepts(schemas, header.Value.Schema, value) : header.Value.Required)
            .Select(header => Headers + "." + header.Name);

    private static bool Accepts(ContractSchemas schemas, IOpenApiSchema schema, string value)
    {
        try
        {
            return schemas.Of(schema).Violations(SentHeader.Judged(value, schema)).Count == 0;
        }
        catch (Exception unevaluable) when (unevaluable is RefResolutionException or JsonSchemaException or ArgumentException or JsonException)
        {
            return true;
        }
    }

    /// <summary>The headers of the message by name, in any case, each as the text it is sent as.</summary>
    private static Dictionary<string, string> HeadersOf(JsonObject message)
    {
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, value) in message[Headers] as JsonObject ?? [])
        {
            headers.TryAdd(name, value?.ToString() ?? string.Empty);
        }

        return headers;
    }

    private static CheckFinding? Finding(FindingReason reason, (string Operation, string Name, JsonObject Message) example, IEnumerable<string> fields) =>
        string.Join(", ", fields) is { Length: > 0 } told ? new CheckFinding(reason, example.Operation + " " + example.Name, told) : null;
}
