using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Application.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// Proposal and decision's port <see cref="ITrafficContractConsolidation"/> answered by Test design's published query
/// <see cref="IDesignTrafficContracts"/> (E2.4): the plain record it answers is translated into the read model of the port, and
/// its refusals into Proposal and decision's own exceptions (§11 Isolation). Translation only: no decision.
/// </summary>
internal sealed class TrafficContractConsolidation(IDesignTrafficContracts contracts) : ITrafficContractConsolidation
{
    public async ValueTask<ConsolidatedContractViewModel> ConsolidateAsync(TeamSpaceId teamSpaceId, string flow, CancellationToken cancellationToken)
    {
        try
        {
            return ToView(await contracts.ConsolidateAsync(teamSpaceId, flow, cancellationToken));
        }
        catch (TrafficFlowNotFoundException notFound)
        {
            throw new ProposedFlowNotFoundException(notFound.Flow, notFound);
        }
        catch (TrafficFlowBoundException bound)
        {
            throw new ProposedFlowBoundException(bound.Flow, bound.Apis, bound);
        }
    }

    private static ConsolidatedContractViewModel ToView(PublishedConsolidatedContract published) => new(
        published.Flow,
        published.Algorithms,
        published.Operations.Select(operation => new ConsolidatedContractViewModel.OperationView(
            operation.Method,
            operation.Path,
            operation.Calls,
            operation.Fields.Select(ToField).ToValueList())).ToValueList(),
        published.ToConfirm.Select(pattern => new ConsolidatedContractViewModel.PatternToConfirmView(pattern.Method, pattern.Pattern, pattern.Calls)).ToValueList(),
        published.LeftOut,
        published.Unread.Select(unread => new ConsolidatedContractViewModel.UnreadView(unread.Kind, unread.Count)).ToValueList(),
        published.Document);

    private static ConsolidatedContractViewModel.InferredFieldView ToField(PublishedConsolidatedContract.InferredFieldView field) => new(
        field.Place,
        field.Path,
        field.Required,
        field.Present,
        field.Of,
        field.Types.Select(type => new ConsolidatedContractViewModel.TypeCountView(type.Type, type.Count)).ToValueList(),
        field.Conflict);
}
