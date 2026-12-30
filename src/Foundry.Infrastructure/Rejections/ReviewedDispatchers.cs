using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ApiExamples;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Grpc;

namespace Foundry.Infrastructure.Rejections;

/// <summary>The dispatchers the examples of a gRPC service need as the files hold them, once corrected and without the rejected ones.</summary>
internal static class ReviewedDispatchers
{
    internal static DispatchPlan Of(TranslatedGrpc service, IEnumerable<ProposedFile> files)
    {
        var contract = GeneratedContractReader.OfGrpc(new ContractDocument(service.Service, string.Empty), service);
        var examples = files.SelectMany(file => ExamplesInPlaceYaml.Of(contract.Api, file.Content)).Select(Held);
        return contract.Dispatchers(new ExampleSet([.. examples]), new ApiMetadataFolder([]));
    }

    private static Example Held(ExampleInPlace example) =>
        new(example.Key with { Operation = new OperationKey(example.Key.Operation.InExamplesFile()) }, ExampleLabel.Of(Technique.Nominal), example.Exchange);
}
