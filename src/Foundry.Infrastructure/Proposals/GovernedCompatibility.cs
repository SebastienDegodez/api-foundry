using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Proposal;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// The anti-corruption layer of Proposal's <see cref="IProposedCompatibility"/>: asks Contract governance's published
/// <see cref="IContractCompatibilities"/> and translates the answer. Decides nothing. The published query is synchronous
/// until Contract governance converts its use cases: its twin answers what the query answers, with no wait on a task.
/// </summary>
internal sealed class GovernedCompatibility(IContractCompatibilities compatibilities) : IProposedCompatibility
{
    public ProposedCompatibility Classify(string current, string proposed) =>
        GovernedViews.Compatibility(compatibilities.Classify(current, proposed));

    public ValueTask<ProposedCompatibility> ClassifyAsync(string current, string proposed, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(Classify(current, proposed));
    }
}
