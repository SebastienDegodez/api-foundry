using Foundry.Domain.Proposal;
using Foundry.Infrastructure.Grpc;
using Microsoft.OpenApi;

namespace Foundry.Infrastructure.Checks;

/// <summary>
/// The examples of a gRPC service in the APIExamples files: one whose answer the mock of Microcks would evaluate instead of giving it fails, as for
/// GraphQL, then its two messages are held against the contract as the bodies of a call of REST (<see cref="BodyConformance"/>).
/// </summary>
internal static class GrpcBodies
{
    internal static CheckResult Check(TranslatedGrpc contract, OpenApiDocument document, IReadOnlyList<ApiExamplesFile> files)
    {
        var schemas = new ContractSchemas(document, together: true);
        return new CheckResult(DeliveryCheck.BodiesConform, [.. files.SelectMany(file => BodyConformance.Examples(file.Tree)).SelectMany(example =>
        {
            var path = example.Operation + " " + example.Name;
            return new[]
            {
                GraphQlBodies.Finding(FindingReason.NotAnsweredAsWritten, path, GraphQlBodies.Evaluated(example.Exchange)),
                GraphQlBodies.Finding(FindingReason.BodyOffContract, path, BodyConformance.Refused(document, schemas, TranslatedGrpc.RequestOf(example.Operation), example.Exchange)
                    .Concat(contract.GivenAgain(example.Operation, example.Exchange)).Distinct()),
            };
        }).OfType<CheckFinding>()]);
    }
}
