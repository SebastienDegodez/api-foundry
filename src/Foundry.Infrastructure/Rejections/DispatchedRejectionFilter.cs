using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Infrastructure.ApiMetadata;
using Foundry.Infrastructure.Grpc;

namespace Foundry.Infrastructure.Rejections;

/// <summary>
/// Takes the rejected examples out of the files (<see cref="YamlRejectionFilter"/>), then writes the dispatchers of a gRPC service again from the
/// examples kept, as they were corrected: those of the generation would name a rejected example, or test a value a person changed.
/// </summary>
internal sealed class DispatchedRejectionFilter : IRejectionFilter
{
    private readonly YamlRejectionFilter examples = new();

    public ProposedFiles WithoutRejected(ProposedFiles files, IReadOnlyList<ReviewItemKey> rejected) => examples.WithoutRejected(files, rejected);

    public ProposedFiles WithoutRejected(ProposedDelivery proposed, IReadOnlyList<ReviewItemKey> rejected)
    {
        var kept = WithoutRejected(proposed.Files(), rejected);
        if (proposed.Contract is not { } contract || TranslatedGrpc.Of(contract.Content.Value) is not { } service)
        {
            return kept;
        }

        var api = proposed.Proposed.Subject.Api;
        var path = new MetadataFileName(ApiSlug.Of(api)).Path();
        var dispatchers = ReviewedDispatchers.Of(service, kept).Written().Select(dispatch => new OperationDispatcher(dispatch.Operation(), dispatch.Dispatcher())).ToList();
        IEnumerable<ProposedFile> written = dispatchers.Count == 0 ? [] : [new ProposedFile(path, YamlApiMetadataWriter.Written(api, dispatchers))];
        return new ProposedFiles([.. kept.Where(file => file.Path != path), .. written]);
    }
}
