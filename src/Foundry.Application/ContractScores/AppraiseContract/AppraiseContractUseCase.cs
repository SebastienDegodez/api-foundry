using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design.Published;
using Foundry.Application.Shared;
using Foundry.Domain.ContractScores.Grid;

namespace Foundry.Application.ContractScores;

/// <summary>
/// Handles <see cref="AppraiseContractQuery"/>: the points the grid in force gives to a contract someone holds, and all there is
/// to correct in it, before it is imported. Nothing is kept: neither the text nor the points, and the score of the API it stands
/// for does not move. A contract that cannot be read is refused with its reason, and so is a partner: the points never leave the company.
/// </summary>
public sealed class AppraiseContractUseCase(IContractReadingsGateway readings, IUserAuthorization authorization)
{
    public ContractAppraisalViewModel Handle(AppraiseContractQuery query, CancellationToken cancellationToken)
    {
        authorization.RequireInternalUser();
        return readings.Read(query.Content, cancellationToken) is { } contract
            ? ContractAppraisalViewModel.Of(ScoringGrid.Appraise(contract))
            : throw Refusal(query.Content);
    }

    private Exception Refusal(string content) => readings.Flaw(content) switch
    {
        { Reason: { } reason } => new ContractNotReadableException(reason),
        { Reference: { } reference } => new ContractNotSelfContainedException(reference),
        _ => new ContractNotSupportedException("contract"),
    };
}
