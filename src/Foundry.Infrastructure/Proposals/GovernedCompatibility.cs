using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Proposal;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// The anti-corruption layer of Proposal's <see cref="IProposedCompatibility"/>: asks Contract governance's published
/// <see cref="IContractCompatibilities"/> and translates the answer. Decides nothing.
/// </summary>
internal sealed class GovernedCompatibility(IContractCompatibilities compatibilities) : IProposedCompatibility
{
    public ProposedCompatibility Classify(string current, string proposed) =>
        GovernedViews.Compatibility(compatibilities.Classify(current, proposed));
}
