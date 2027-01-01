#pragma warning disable CS9113, CA1822 // a stub: its tests come first
namespace Foundry.Application.Proposal;

public sealed class DiscardProposalUseCase(IProposalAccess proposals, IKeptDecisionsGateway journal)
{
    public Task HandleAsync(DiscardProposalCommand command, CancellationToken cancellationToken) => Task.CompletedTask;
}
