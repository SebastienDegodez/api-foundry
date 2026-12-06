using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="ValidateEditedValueQuery"/>: what the schema of the contract says of the edited value, through the
/// <see cref="IValueConformance"/> (E5.5); or <see cref="ProposalNotFoundException"/>. Nothing is stored, nothing raised.
/// Port of ValidateEditedValueHandler.java.
/// </summary>
public sealed class ValidateEditedValueUseCase(IProposalRepository proposals, IValueConformance conformance)
{
    public ConformanceFindings Handle(ValidateEditedValueQuery query)
    {
        var proposal = proposals.Find(query.ProposalId, query.TeamSpaceId)
            ?? throw new ProposalNotFoundException(query.ProposalId);
        return proposal.Judge(query.Key, query.Edit, conformance);
    }
}
