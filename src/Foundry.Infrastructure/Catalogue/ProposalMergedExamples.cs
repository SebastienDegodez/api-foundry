using Foundry.Application.Catalogue;
using Foundry.Application.Proposal;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IMergedExamplesGateway"/> (FR-102, FR-104): asks Proposal and decision's published
/// <see cref="ListMergedExamplesUseCase"/> for the examples a merged pull request delivered, every team space together. The
/// composition of the two contexts lives here, never in a use case.
/// </summary>
public sealed class ProposalMergedExamples(ListMergedExamplesUseCase merged) : IMergedExamplesGateway
{
    public IReadOnlyList<MergedApiExample> Merged() =>
    [
        .. merged.Handle(new ListMergedExamplesQuery()).Select(example => new MergedApiExample(
            example.Api, example.Operation, example.Example, example.Technique, example.Status, example.Origins,
            example.ReviewedBy, example.ReviewedAt, example.MergedAt)),
    ];
}
