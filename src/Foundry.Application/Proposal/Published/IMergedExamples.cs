namespace Foundry.Application.Proposal.Published;

/// <summary>
/// Published query interface of the examples delivered by merged pull requests (FR-102, FR-104, NFR-02): one example per API
/// version and per example, by its last merged delivery, whatever the team space, as plain records. Synchronous while the
/// downstream port it serves is (the catalogue's <c>IMergedExamplesGateway</c>). Implemented by MergedExampleList of Proposal and decision.
/// </summary>
public interface IMergedExamples
{
    /// <summary>The examples whose pull request merged, each by its last merged delivery; never one of a pull request still open or closed without a merge.</summary>
    IReadOnlyList<MergedExampleViewModel> Merged();
}
