using Foundry.Domain.Proposal;

namespace Foundry.Application.PipelineGeneration;

/// <summary>
/// Handles <see cref="PlanMetadataMergeQuery"/> (#626 AC-07): reads the API's APIMetadata file among the files of its folder,
/// has the domain decide which proposed dispatchers are new to it (<see cref="DispatchersMerge"/>), and answers the merged
/// text the entry point writes: the file as it is with the new dispatchers added, or the proposal when there is no file yet;
/// a file of another API or version fixes nothing for this one, and is refused rather than merged into.
/// The generation already left out each dispatcher another APIMetadata file of the API fixes. It writes nothing.
/// </summary>
public sealed class PlanMetadataMergeUseCase(IApiExamplesFolderGateway folder, IApiMetadataText text)
{
    public async Task<MetadataMergeViewModel> HandleAsync(PlanMetadataMergeQuery query, CancellationToken cancellationToken)
    {
        var target = (await folder.ReadAsync(query.Into, cancellationToken)).FirstOrDefault(file => file.Path == query.Into)?.Content;
        var proposal = query.Proposal.Content;
        var merge = DispatchersMerge.Of(target is null ? [] : text.FixedOperations(query.Api, target), text.FixedOperations(query.Api, proposal));
        return new MetadataMergeViewModel(merge.AddsNothing() ? null : text.Merged(query.Api, target, proposal, merge.Added));
    }
}
