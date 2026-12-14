using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ProjectApiExamplesCommand"/> (FR-102, FR-104), right after <see cref="ProjectCatalogueUseCase"/> in the
/// same pass: keeps on each entry of the internal view the pass kept the examples a merged pull request delivered for its
/// version in force, every team space together, as Proposal and decision lists them through
/// <see cref="IMergedExamplesGateway"/>; nothing else of the view changes. Before the first pass of the catalogue, it keeps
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

        var merged = (await examples.MergedAsync(cancellationToken)).ToLookup(example => example.Api);
        var examined = kept.WithEach(entry => entry.ExaminedAs(ApiExamples.Of(merged[entry.Api.Identity].Select(Delivered))));

        // The write of the internal view is the one write of the pass: the stop token is checked before it, then it finishes under a budget.
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await catalogue.WriteAsync(examined, budget.Token);
    }

    private static DeliveredApiExample Delivered(MergedApiExample merged) => new(
        new ExampleOfOperation(new OperationKey(merged.Operation), merged.Example),
        new ExampleTrace(
            new ExampleMaking(new ExampleAnswer(merged.Technique, merged.Status), merged.Origins.ToValueList()),
            new ExampleEndorsement(merged.ReviewedBy is { } name ? new ExampleReviewer(name, merged.ReviewedAt) : null, merged.MergedAt)));
}
