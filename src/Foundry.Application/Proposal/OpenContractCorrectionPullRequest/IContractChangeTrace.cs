using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port: traces in the team space's contract changes journal the pull request a person opened to correct or update a
/// contract file, in their name, with its address (E1.13, PRD §11 Audit). Synchronous and best-effort: an entry the
/// journal could not keep is logged, and the opening stands.
/// </summary>
public interface IContractChangeTrace
{
    void Trace(TeamSpaceId teamSpaceId, Reviewer author, ChangedContract changed, OpenedPullRequest opened);
}
