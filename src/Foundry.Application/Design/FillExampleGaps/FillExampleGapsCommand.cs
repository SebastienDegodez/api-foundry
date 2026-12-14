using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Command: ask the AI of the team space about the gaps of the examples of the proposal <paramref name="ProposalId"/>, a design
/// of the contract of <paramref name="Source"/> with these techniques (none selected: the standard ones), and keep its answers
/// (E4.4, E4.5), the call in the team space's journal and the answers in its AI outputs (E1.7). It returns nothing: the
/// generation then reads the kept answers.
/// </summary>
public sealed record FillExampleGapsCommand(
    ProposalId ProposalId,
    TeamSpaceId TeamSpaceId,
    ExampleGapSource Source,
    IReadOnlyList<Technique> Techniques,
    AiRegeneration AiRegeneration);
