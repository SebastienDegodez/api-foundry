using Foundry.Application.Design;
using Foundry.Application.Shared.Proposal;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's port <see cref="IProposalSubmissions"/> answered by Proposal's open host service
/// <see cref="SubmitProposalUseCase"/> (E4.3): the submission is delegated to it.
/// </summary>
public sealed class ProposalSubmissions(SubmitProposalUseCase submit) : IProposalSubmissions
{
    public void Submit(SubmitProposalCommand command) => submit.Handle(command);

    public Task SubmitAsync(SubmitProposalCommand command, CancellationToken cancellationToken) => submit.HandleAsync(command, cancellationToken);
}
