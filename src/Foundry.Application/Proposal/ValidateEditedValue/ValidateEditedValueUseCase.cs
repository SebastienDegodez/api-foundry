using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="ValidateEditedValueQuery"/>: what the schema of the contract says of the edited value, through the
/// <see cref="IValueConformance"/> (E5.5); or <see cref="ProposalNotFoundException"/>. Nothing is stored, nothing raised.
/// </summary>
public sealed class ValidateEditedValueUseCase
{
    private readonly IProposalRepository proposals;
    private readonly IValueConformance conformance;

    public ValidateEditedValueUseCase(IProposalRepository proposals, IValueConformance conformance)
    {
        this.proposals = proposals;
        this.conformance = conformance;
    }

    public async Task<ConformanceFindings> HandleAsync(ValidateEditedValueQuery query, CancellationToken cancellationToken)
    {
        var proposal = await proposals.FindAsync(query.ProposalId, query.TeamSpaceId, cancellationToken)
            ?? throw new ProposalNotFoundException(query.ProposalId);
        return proposal.Judge(query.Key, query.Edit, conformance);
    }
}
