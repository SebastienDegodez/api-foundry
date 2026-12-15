using Foundry.Application.PipelineGeneration;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;

namespace Foundry.Cli;

/// <summary>
/// The APIMetadata file a run delivers (#626): the API's APIMetadata file <paramref name="Into"/>, beside its examples
/// file, the checked one with the dispatchers no file of the API fixes yet, if any, and what merging it into the API's
/// file adds. The API's file is never overwritten: its new dispatchers are added.
/// </summary>
internal sealed record MetadataDelivery(string Into, ProposedFile? Proposal, MetadataMergeViewModel? Merge)
{
    private const string ExamplesSuffix = ".examples.yaml";

    /// <summary>
    /// The APIMetadata file of the API's folder and what merging the run's into it adds; none when the run has none and
    /// <c>--merge-into</c> does not name an <c>&lt;api&gt;.examples.yaml</c> file to name it after.
    /// </summary>
    public static async Task<MetadataDelivery?> PlanAsync(GenerationPipeline pipeline, GenerationRun run, string apiFolder, string? mergeInto, CancellationToken cancellationToken)
    {
        var proposal = run.MetadataFile();
        if (Name(mergeInto, proposal) is not { } name)
        {
            return null;
        }

        var into = Path.Combine(apiFolder, name);
        return new MetadataDelivery(into, proposal, proposal is null ? null : await pipeline.PlanMetadataMergeAsync(run, proposal, into, cancellationToken));
    }

    /// <summary>The text to write at the API's APIMetadata file; none when no dispatcher is new to it.</summary>
    public string? Text => Merge?.Merged;

    /// <summary>Whether a merge names the file: the run proposes dispatchers for it, or it exists, left as it is.</summary>
    public bool Concerned() => Proposal is not null || File.Exists(Into);

    /// <summary>The checked files with the APIMetadata file as merged into the API's own, left out when nothing in it is new.</summary>
    public DeliveryExportViewModel Merged(DeliveryExportViewModel export) =>
        Proposal is null
            ? export
            : new(export.ArchiveName, [.. export.Files.SelectMany(file => file != Proposal ? [file] : Text is { } text ? new[] { file with { Content = text } } : [])], export.Archive());

    /// <summary>
    /// The name of the API's APIMetadata file: that of its examples file of <c>--merge-into</c>, <c>&lt;api&gt;.examples.yaml</c>
    /// giving <c>&lt;api&gt;.metadata.yaml</c>; the name of the checked file otherwise.
    /// </summary>
    private static string? Name(string? mergeInto, ProposedFile? proposal) =>
        Path.GetFileName(mergeInto) is { } examples && examples.EndsWith(ExamplesSuffix, StringComparison.Ordinal)
            ? examples[..^ExamplesSuffix.Length] + ".metadata.yaml"
            : Path.GetFileName(proposal?.Path);
}
