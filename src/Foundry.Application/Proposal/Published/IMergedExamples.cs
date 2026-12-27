namespace Foundry.Application.Proposal.Published;

/// <summary>
/// Published query interface of the examples delivered by merged pull requests (FR-102, FR-104, NFR-02): one example per API
/// version and per example, by its last merged delivery, whatever the team space, as plain records. Implemented by MergedExampleList of
/// Proposal and decision, for the catalogue's <c>IMergedExamplesGateway</c>.
/// </summary>
public interface IMergedExamples
{
    /// <summary>The examples whose pull request merged, each by its last merged delivery; never one of a pull request still open or closed without a merge.</summary>
    ValueTask<MergedExampleFacts> MergedAsync(CancellationToken cancellationToken);
}

/// <summary>
/// The examples delivered, and whether the journal of every team space was read whole: when it was not, one of these examples may
/// have been delivered again since, and another may be missing.
/// </summary>
public sealed record MergedExampleFacts(IReadOnlyList<MergedExampleFact> Examples, bool ReadWhole);
