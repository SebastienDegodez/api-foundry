using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.PipelineGeneration;

/// <summary>
/// Handles <see cref="PlanExamplesMergeQuery"/> (E1.6): reads the APIExamples files of the folder of the API's examples
/// file, has the domain decide which proposed examples are new (<see cref="HeldExamples"/>), and answers the merged text
/// the entry point writes, with what the merge finds per operation of the contract. It writes nothing.
/// </summary>
public sealed class PlanExamplesMergeUseCase(IApiExamplesFolderGateway folder, IApiExamplesText text)
{
    public async Task<ExamplesMergeViewModel> HandleAsync(PlanExamplesMergeQuery query, CancellationToken cancellationToken)
    {
        var api = query.Contract.Api;
        var files = query.MergeInto is { } target ? await folder.ReadAsync(target, cancellationToken) : [];
        var held = Held(api, files);
        var merge = held.Merge(Held(api, [new FolderFile(query.Proposal.Path, query.Proposal.Content)]));
        var merged = query.MergeInto is null || merge.AddsNothing()
            ? null
            : text.Merged(api, files.FirstOrDefault(file => file.Path == query.MergeInto)?.Content, query.Proposal.Content, merge.Added);
        return new ExamplesMergeViewModel(merged, [.. query.Contract.OperationKeys().Select(operation => new OperationMergeViewModel(
            operation.Value,
            query.Contract.DeclaredStatuses(operation),
            held.NamesOf(operation),
            merge.AddedTo(operation),
            [.. merge.SkippedOf(operation).Select(skipped => new SkippedExampleViewModel(skipped.Example.Name, skipped.File))]))]);
    }

    private HeldExamples Held(ApiIdentity api, IEnumerable<FolderFile> files) =>
        HeldExamples.Of(api, files.Select(file => text.Read(file.Path, file.Content)).OfType<NamedExamplesFile>());
}
