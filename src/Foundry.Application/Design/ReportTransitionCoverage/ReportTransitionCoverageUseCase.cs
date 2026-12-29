using Foundry.Application.Design.Published;
using Foundry.Application.Shared;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="ReportTransitionCoverageQuery"/> (E3.5): the lifecycles <c>state.transitions v1</c> reads in the
/// contract, their transitions described along the contract's and the team's links, with the transitions the team declares;
/// covered on possible, the declared ones no example describes named. None when the team switched
/// <c>state.transitions</c> off (E1.12). A contract that is not OpenAPI 3.x reports none on none: the coverage never fails on
/// it. Nothing is stored. Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class ReportTransitionCoverageUseCase
{
    private readonly IWorkflowContractsGateway contracts;
    private readonly IWorkflowTeamInputsGateway team;
    private readonly IUserAuthorization user;

    public ReportTransitionCoverageUseCase(IWorkflowContractsGateway contracts, IWorkflowTeamInputsGateway team, IUserAuthorization user)
    {
        this.contracts = contracts;
        this.team = team;
        this.user = user;
    }

    public async ValueTask<TransitionCoverage> ReportAsync(ReportTransitionCoverageQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpaceId);
        if ((await team.DisabledAlgorithmsAsync(query.TeamSpaceId, cancellationToken)).Disables(StateTransitionsV1.Algorithm))
        {
            return TransitionCoverage.None();
        }

        return await ReadAsync(query, cancellationToken) is { } contract
            ? View(StateTransitionsV1.Lifecycles(new LinkedContract(contract, TeamDeclaredLinks.Of(await team.DeclaredLinksAsync(query.TeamSpaceId, cancellationToken), contract))).Coverage(await DeclaredAsync(query, cancellationToken)))
            : TransitionCoverage.None();
    }

    private async ValueTask<WorkflowContract?> ReadAsync(ReportTransitionCoverageQuery query, CancellationToken cancellationToken)
    {
        try
        {
            return await contracts.ReadAsync(query.Contract, cancellationToken);
        }
        catch (ContractNotSupportedException)
        // Stryker disable once Block : Stryker ends the mutated method with return default, the null this block returns
        {
            return null;
        }
    }

    private async ValueTask<DeclaredTransitions> DeclaredAsync(ReportTransitionCoverageQuery query, CancellationToken cancellationToken) =>
        new((await team.DeclaredTransitionsAsync(query.TeamSpaceId, cancellationToken)).Transitions
            .Select(declared => new DeclaredTransition(declared.Field, new StateTransition(declared.From, declared.To)))
            .ToValueList());

    private static TransitionCoverage View(LifecycleCoverage coverage) =>
        new(
            coverage.Tally.Covered,
            coverage.Tally.Possible,
            coverage.Missing.Select(missing => new TransitionCoverage.MissingTransition(missing.Field, missing.Transition.From, missing.Transition.To)).ToValueList());
}
