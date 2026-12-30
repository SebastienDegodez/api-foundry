using System.Text.Json.Nodes;
using Foundry.Domain.Proposal;
using Foundry.Infrastructure.AsyncApi;
using Foundry.Infrastructure.Yaml;
using Microsoft.OpenApi;

namespace Foundry.Infrastructure.Checks;

/// <summary>
/// The content of each message of the APIExamples files against the schema the contract gives it, as <see cref="BodyConformance"/>
/// does for a request, whose rules it applies: the contract is read as the requests its messages are told as
/// (<see cref="TranslatedEvents"/>). The fields refused are told as those of the message (<c>payload.amount</c>).
/// </summary>
internal static class EventBodies
{
    private const string Payload = "payload";
    private const string Body = "body";

    internal static CheckResult Check(TranslatedEvents events, OpenApiDocument? document, IReadOnlyList<ApiExamplesFile> files)
    {
        if (document is null)
        {
            return CheckResult.Passed(DeliveryCheck.BodiesConform);
        }

        var schemas = new ContractSchemas(document);
        return new CheckResult(DeliveryCheck.BodiesConform, [.. files
            .SelectMany(file => BodyConformance.Examples(file.Tree))
            .Select(example => Finding(example.Operation, example.Name, Refused(example)))
            .OfType<CheckFinding>()]);

        List<string> Refused((string Operation, string Name, JsonObject Exchange) example) =>
            events.MessageOf(example.Operation, example.Name)?.Request is { } request
            && example.Exchange["eventMessage"] is JsonObject message && message.TryGetPropertyValue(Payload, out var payload)
                ? [.. BodyConformance.RefusedRequest(document, schemas, request, MessagePayload.Read(payload)).Select(field => field == Body ? Payload : Payload + "." + field)]
                : [];
    }

    private static CheckFinding? Finding(string operation, string name, List<string> fields) =>
        fields.Count == 0 ? null : new CheckFinding(FindingReason.BodyOffContract, operation + " " + name, string.Join(", ", fields));
}
