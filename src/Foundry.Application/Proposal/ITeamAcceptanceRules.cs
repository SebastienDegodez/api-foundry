using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port: « Does this team space allow Foundry to accept items on its own, and above which threshold? » (E4.3, E1.13).
/// The composition root answers it from Team context's published <c>RetrieveAutomaticAcceptance</c>: the key
/// <c>autoAccept: true</c> of the team space's <c>.foundry/config.yaml</c> and its confidence threshold; deny by
/// default. Evolution rule: additions only; the question and its answer keep their meaning.
/// </summary>
public interface ITeamAcceptanceRules
{
    /// <summary>Every team space allows nothing: for a reader that holds no rule.</summary>
    static readonly ITeamAcceptanceRules Denied = new DeniedTeamAcceptanceRules();

    AcceptanceSetting Of(TeamSpaceId teamSpaceId);

    ValueTask<AcceptanceSetting> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}

internal sealed class DeniedTeamAcceptanceRules : ITeamAcceptanceRules
{
    public AcceptanceSetting Of(TeamSpaceId teamSpaceId) => AcceptanceSetting.Denied;

    public ValueTask<AcceptanceSetting> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(AcceptanceSetting.Denied);
}
