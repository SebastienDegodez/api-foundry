using Foundry.Application.Shared;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="ValidateEditedValueQuery"/>: what the schema of the contract says of the edited value, through the
/// <see cref="IValueConformance"/> (E5.5); or <see cref="ProposalNotFoundException"/>. Nothing is stored, nothing raised.
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class ValidateEditedValueUseCase
{
    private readonly IProposalRepository proposals;
    private readonly IValueConformance conformance;
    private readonly IUserAuthorization user;

    public ValidateEditedValueUseCase(IProposalRepository proposals, IValueConformance conformance, IUserAuthorization user)
    {
        this.proposals = proposals;
        this.conformance = conformance;
        this.user = user;
    }

    public async Task<ConformanceFindings> HandleAsync(ValidateEditedValueQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpaceId);
        var proposal = await proposals.FindAsync(query.ProposalId, query.TeamSpaceId, cancellationToken)
            ?? throw new ProposalNotFoundException(query.ProposalId);
        return proposal.Judge(query.Key, query.Edit, conformance);
    }
}
