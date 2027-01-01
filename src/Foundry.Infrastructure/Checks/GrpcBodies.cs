using System.Text.Json.Nodes;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Infrastructure.Grpc;
using Foundry.Infrastructure.Rejections;
using Microsoft.OpenApi;

namespace Foundry.Infrastructure.Checks;

/// <summary>
/// The examples of a gRPC service in the APIExamples files: one whose answer the mock of Microcks would evaluate instead of giving it fails, as for
/// GraphQL, and so does one whose request always gets an earlier example, which is named; then its two messages are held against the contract as the bodies of a call of REST (<see cref="BodyConformance"/>).
/// </summary>
internal static class GrpcBodies
{
    internal static CheckResult Check(TranslatedGrpc contract, OpenApiDocument document, IReadOnlyList<ApiExamplesFile> files)
    {
        var unreachable = ReviewedDispatchers.Of(contract, files.Select(file => file.File)).Unreachable().ToDictionary(found => found.Operation.Value + " " + found.Example.Example.Value, found => found.Example.Reached.Value);
        var schemas = new ContractSchemas(document, together: true);
        return new CheckResult(DeliveryCheck.BodiesConform, [.. files.SelectMany(file => BodyConformance.Examples(file.Tree)).SelectMany(example =>
        {
            var path = example.Operation + " " + example.Name;
            return new[]
            {
                GraphQlBodies.Finding(FindingReason.NotAnsweredAsWritten, path, Evaluated(example.Exchange)),
                unreachable.TryGetValue(path, out var reached) ? new CheckFinding(FindingReason.SameArgumentsAsBefore, path, reached) : null,
                GraphQlBodies.Finding(FindingReason.BodyOffContract, path, BodyConformance.Refused(document, schemas, TranslatedGrpc.RequestOf(example.Operation), example.Exchange)
                    .Select(field => field.Place).Concat(contract.GivenAgain(example.Operation, example.Exchange)).Distinct()),
            };
        }).OfType<CheckFinding>()]);
    }

    /// <summary>What Microcks would evaluate instead of giving it, an expression Foundry writes for GraphQL included: a mock of gRPC gives no changing value.</summary>
    private static string[] Evaluated(JsonObject exchange) =>
        (exchange["response"] as JsonObject)?["body"] is { } answer && GraphQlAnswering.IsEvaluated(answer.ToJsonString()) ? ["response"] : [];
}
