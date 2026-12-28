using Foundry.Application.Shared;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="RetrieveSourceContractQuery"/>: the contract the proposal tells it is designed from, none when its
/// producer gave none; or <see cref="ProposalNotFoundException"/>. Nothing is stored, no event is raised.
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class RetrieveSourceContractUseCase(IProposalRepository proposals, IUserAuthorization user)
{
    public async Task<SourceContract?> HandleAsync(RetrieveSourceContractQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpaceId);
        var told = new ToldContract();
        (await proposals.FindAsync(query.ProposalId, query.TeamSpaceId, cancellationToken) ?? throw new ProposalNotFoundException(query.ProposalId)).DescribeTo(told);
        return told.Told;
    }

    private sealed class ToldContract : IProposalDescription
    {
        internal SourceContract? Told { get; private set; }

        public void Contract(SourceContract contract) => Told = contract;
    }
}
