using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port: the raw reads and writes behind the trace of a pull request a person opened (E1.5, E1.13, FR-104, PRD §11 Audit):
/// the clock, the team space's decision journal and its delivered examples journal, and the status reader of the APIExamples
/// files. It holds no rule and catches nothing: <see cref="PullRequestTraces"/> decides, and logs whatever it cannot keep.
/// Synchronous, like the journals it forwards to.
/// </summary>
public interface IPullRequestJournals
{
    DateTimeOffset Now();

    void Record(TeamSpaceId teamSpaceId, ProposalItemDecided decided);

    IReadOnlyList<ProposalItemDecided> Decisions(TeamSpaceId teamSpaceId);

    ExampleStatuses StatusesOf(ProposedFiles files);

    void Deliver(TeamSpaceId teamSpaceId, ExamplePullRequestOpened opened);
}
