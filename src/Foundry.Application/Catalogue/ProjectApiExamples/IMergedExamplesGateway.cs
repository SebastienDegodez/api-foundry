namespace Foundry.Application.Catalogue;

/// <summary>
/// Port of <see cref="ProjectApiExamplesUseCase"/> (FR-102, FR-104, NFR-02): the examples Proposal and decision delivered by a
/// merged pull request, every team space together. Owned by the catalogue, so that no use case of the catalogue calls a use
/// case of Proposal and decision: the adapter asks its published query and brings back names, codes and dates only.
/// </summary>
public interface IMergedExamplesGateway
{
    /// <summary>Each example delivered by a merged pull request, by its last merged delivery.</summary>
    ValueTask<MergedApiExamples> MergedAsync(CancellationToken cancellationToken);
}

/// <summary>The examples delivered, and whether every journal that tells them was read whole.</summary>
public sealed record MergedApiExamples(IReadOnlyList<MergedApiExample> Examples, bool ReadWhole);
