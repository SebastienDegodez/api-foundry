using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port read by the adapter of <see cref="IPullRequestJournals"/> (FR-104): the status of the response of each example the APIExamples files of a
/// delivery give, read from their text only, so that the delivered examples journal tells a nominal example from an error
/// one. A file it cannot read gives no status.
/// </summary>
public interface IExampleStatuses
{
    /// <summary>The status of each example of these files, by its operation and name.</summary>
    ExampleStatuses Of(ProposedFiles files);
}
