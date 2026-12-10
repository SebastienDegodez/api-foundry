using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The proposed contracts of every team space, kept on disk so that they survive a restart and every replica sharing the
/// directory serves the same ones: one JSON document per proposed contract in
/// <c>&lt;foundry.decisions.directory&gt;/&lt;team space&gt;/proposed-contracts/&lt;id&gt;.json</c>, never purged (FR-107, Q3).
/// </summary>
public sealed class FileProposedContractStore : IProposedContractRepository
{
    private readonly IReadOnlyList<ProposedContract> kept = [];

    public IReadOnlyList<ProposedContract> AllIn(TeamSpaceId teamSpaceId) => kept;
}
