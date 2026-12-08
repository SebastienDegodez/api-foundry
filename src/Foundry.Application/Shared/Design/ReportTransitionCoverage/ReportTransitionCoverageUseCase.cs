using Foundry.Application.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// Handles <see cref="ReportTransitionCoverageQuery"/> (E3.5): the lifecycles <c>state.transitions v1</c> reads in the
/// contract, their transitions described along the contract's and the team's links, with the transitions the team declares;
/// covered on possible, the declared ones no example describes named. None when the team switched
/// <c>state.transitions</c> off (E1.12). A contract that is not OpenAPI 3.x reports none on none: the coverage never fails on
/// it. Nothing is stored.
/// </summary>
public sealed class ReportTransitionCoverageUseCase
{
    private readonly IWorkflowContractsGateway contracts;
    private readonly TeamDeclaredLinks links;
    private readonly RetrieveTeamTransitionsUseCase transitions;
    private readonly RetrieveDisabledAlgorithmsUseCase disabled;

    public ReportTransitionCoverageUseCase(
        IWorkflowContractsGateway contracts,
        RetrieveTeamLinksUseCase links,
        RetrieveTeamTransitionsUseCase transitions,
        RetrieveDisabledAlgorithmsUseCase disabled)
    {
        this.disabled = disabled;
        this.contracts = contracts;
        this.links = new TeamDeclaredLinks(links);
        this.transitions = transitions;
    }

    public TransitionCoverage Report(ReportTransitionCoverageQuery query)
    {
        if (disabled.Handle(new RetrieveDisabledAlgorithmsQuery(query.TeamSpaceId)).Disables(StateTransitionsV1.Algorithm))
        {
            return TransitionCoverage.None();
        }

        return Read(query) is { } contract
            ? View(StateTransitionsV1.Lifecycles(new LinkedContract(contract, links.Of(query.TeamSpaceId, contract))).Coverage(Declared(query)))
            : TransitionCoverage.None();
    }

    private WorkflowContract? Read(ReportTransitionCoverageQuery query)
    {
        try
        {
            return contracts.Read(query.Contract);
        }
        catch (ContractNotSupportedException)
        // Stryker disable once Block : Stryker ends the mutated method with return default, the null this block returns
        {
            return null;
        }
    }

    private DeclaredTransitions Declared(ReportTransitionCoverageQuery query) =>
        new(transitions.Retrieve(new RetrieveTeamTransitionsQuery(query.TeamSpaceId)).Transitions
            .Select(declared => new DeclaredTransition(declared.Field, new StateTransition(declared.From, declared.To)))
            .ToValueList());

    private static TransitionCoverage View(LifecycleCoverage coverage) =>
        new(
            coverage.Tally.Covered,
            coverage.Tally.Possible,
            coverage.Missing.Select(missing => new TransitionCoverage.MissingTransition(missing.Field, missing.Transition.From, missing.Transition.To)).ToValueList());
}
