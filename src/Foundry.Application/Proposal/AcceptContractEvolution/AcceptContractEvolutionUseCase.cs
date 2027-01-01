using Foundry.Application.Design.Published;
using Foundry.Application.Proposal.Published;
using Foundry.Application.Shared;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Handles <see cref="AcceptContractEvolutionCommand"/>: to write.</summary>
#pragma warning disable CS9113, CA1822 // to write
public sealed class AcceptContractEvolutionUseCase(
    IContractsOfTeamSpace contracts,
    IContractEvolutionRepository evolutions,
    IContractChangeSources sources,
    IContractEvolutionWording wording,
    IPullRequestForgeGateway forge,
    IContractChangeJournal journal)
{
    public Task HandleAsync(AcceptContractEvolutionCommand command, CancellationToken cancellationToken) => Task.CompletedTask;
}
