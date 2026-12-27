using Foundry.Application.Catalogue;
using Foundry.Application.Proposal.Published;
using Foundry.Domain.Catalogue;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IMergedExamplesGateway"/> (FR-102, FR-104): asks Proposal and decision's published
/// <see cref="IMergedExamples"/> for the examples a merged pull request delivered, every team space together, each with its
/// last test in Microcks (EP-001-S13), translated into the catalogue's <see cref="ExampleReplay"/>: an outcome the catalogue
/// does not know reads as no last test. The composition of the two contexts lives here, never in a use case.
/// </summary>
internal sealed class ProposalMergedExamples(IMergedExamples merged) : IMergedExamplesGateway
{
    public async ValueTask<MergedApiExamples> MergedAsync(CancellationToken cancellationToken)
    {
        var facts = await merged.MergedAsync(cancellationToken);
        return new MergedApiExamples([.. facts.Examples.Select(ExampleOf)], facts.ReadWhole);
    }

    private static MergedApiExample ExampleOf(MergedExampleFact example) => new(
        example.Api, example.Operation, example.Example, example.Technique, example.Status, example.Origins,
        example.ReviewedBy, example.ReviewedAt, example.MergedAt)
    {
        Replay = example.LastTest is { } test ? ExampleReplay.Of(test.Outcome, test.At) : null,
        DeliveredOnce = example.DeliveredOnce,
    };
}
