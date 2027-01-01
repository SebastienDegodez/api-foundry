using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Read model: an evolution as the team space that proposed it follows it: what it asked, where it stands, and the pull request once opened. It has no
/// place for the reason of a rejection, nor for the lines of the contract around a change (NFR-02).
/// </summary>
public sealed record SentEvolutionViewModel(SentEvolution Sent, EvolutionState State, PullRequestAddress? PullRequest)
{
    internal static SentEvolutionViewModel Of(ContractEvolution evolution)
    {
        var (filed, (api, rationale)) = evolution.File();
        return new(new(evolution.Id, filed, api, rationale.Reason), evolution.State, evolution.Decision()?.Outcome.PullRequest);
    }
}

/// <summary>What was proposed: who and when, for which API, and why.</summary>
public sealed record SentEvolution(EvolutionId Id, FiledEvolution Filed, ApiIdentity Api, string Reason);
