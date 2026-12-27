using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ProjectApiExamplesCommand"/> (FR-102, FR-104), right after <see cref="ProjectCatalogueUseCase"/> in the
/// same pass: keeps on each entry of the internal view the pass kept the examples a merged pull request delivered for its
/// version in force, every team space together, as Proposal and decision lists them through
/// <see cref="IMergedExamplesGateway"/>, each with its last test in Microcks (EP-001-S13); and whether
/// the journals that tell them were read whole; nothing else of the view changes. Before the first pass of the catalogue, it keeps
/// nothing.
/// </summary>
public sealed class ProjectApiExamplesUseCase(ICatalogueStoreGateway catalogue, IMergedExamplesGateway examples)
{
    public async Task HandleAsync(ProjectApiExamplesCommand command, CancellationToken cancellationToken)
    {
        if (await catalogue.ReadAsync(cancellationToken) is not { } kept)
        {
            return;
        }

        var delivered = await examples.MergedAsync(cancellationToken);
        var merged = delivered.Examples.ToLookup(example => example.Api);
        var examined = kept.WithEach(entry => entry.ExaminedAs(ApiExamples.Of(merged[entry.Api.Identity].Select(Delivered)) with { ReadWhole = delivered.ReadWhole }));

        // The write of the internal view is the one write of the pass: it takes the stop token, refuses a stop of the host before it writes, and ends the pass.
        await catalogue.WriteAsync(examined, cancellationToken);
    }

    private static DeliveredApiExample Delivered(MergedApiExample merged) => new(
        new ExampleOfOperation(new OperationKey(merged.Operation), merged.Example),
        new ExampleTrace(
            new ExampleMaking(new ExampleAnswer(merged.Technique, merged.Status), merged.Origins.ToValueList()),
            new ExampleProof(
                new ExampleEndorsement(merged.ReviewedBy is { } name ? new ExampleReviewer(name, merged.ReviewedAt) : null, new ExampleDelivery(merged.MergedAt, merged.DeliveredOnce)),
                merged.Replay)));
}
