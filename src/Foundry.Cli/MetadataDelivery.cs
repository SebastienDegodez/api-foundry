using Foundry.Application.PipelineGeneration;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;

namespace Foundry.Cli;

/// <summary>
/// The APIMetadata file a run delivers (#626): the API's APIMetadata file <paramref name="Into"/>, beside its examples
/// file, and what merging the checked one into it adds. The file is never overwritten: its new dispatchers are added.
/// </summary>
internal sealed record MetadataDelivery(ProposedFile Proposal, string Into, MetadataMergeViewModel Merge)
{
    private const string ExamplesSuffix = ".examples.yaml";

    public static async Task<MetadataDelivery> PlanAsync(GenerationPipeline pipeline, ProposedFile proposal, string into, CancellationToken cancellationToken) =>
        new(proposal, into, await pipeline.PlanMetadataMergeAsync(proposal, into, cancellationToken));

    /// <summary>
    /// The name of the API's APIMetadata file: that of its examples file of <c>--merge-into</c>, <c>&lt;api&gt;.examples.yaml</c>
    /// giving <c>&lt;api&gt;.metadata.yaml</c>; the name of the checked file otherwise.
    /// </summary>
    public static string Name(string? mergeInto, ProposedFile proposal) =>
        Path.GetFileName(mergeInto) is { } examples && examples.EndsWith(ExamplesSuffix, StringComparison.Ordinal)
            ? examples[..^ExamplesSuffix.Length] + ".metadata.yaml"
            : Path.GetFileName(proposal.Path);

    /// <summary>The checked files with the APIMetadata file as merged into the API's own, left out when nothing in it is new.</summary>
    public DeliveryExportViewModel Merged(DeliveryExportViewModel export) =>
        new(export.ArchiveName,
            [.. export.Files.SelectMany(file => file != Proposal ? [file] : Merge.Merged is { } merged ? new[] { file with { Content = merged } } : [])],
            export.Archive());
}
