using Foundry.Application.Catalogue;
using Foundry.Application.Proposal.Published;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IMergedExamplesGateway"/> (FR-102, FR-104): asks Proposal and decision's published
/// <see cref="IMergedExamples"/> for the examples a merged pull request delivered, every team space together. The
/// composition of the two contexts lives here, never in a use case.
/// </summary>
public sealed class ProposalMergedExamples(IMergedExamples merged) : IMergedExamplesGateway
{
    public IReadOnlyList<MergedApiExample> Merged() =>
    [
        .. merged.Merged().Select(example => new MergedApiExample(
            example.Api, example.Operation, example.Example, example.Technique, example.Status, example.Origins,
            example.ReviewedBy, example.ReviewedAt, example.MergedAt)),
    ];

    /// <summary>Pure: the published query is read in memory, nothing is awaited.</summary>
    public ValueTask<IReadOnlyList<MergedApiExample>> MergedAsync(CancellationToken cancellationToken) => ValueTask.FromResult(Merged());
}
