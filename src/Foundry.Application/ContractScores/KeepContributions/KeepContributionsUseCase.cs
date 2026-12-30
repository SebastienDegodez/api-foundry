using Foundry.Application.Shared;
using Foundry.Domain.ContractScores;
using Foundry.Domain.ContractScores.Contributions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractScores;

/// <summary>
/// Handles <see cref="KeepContributionsCommand"/>, at the end of a pass of the catalogue: counts what Foundry and Microcks add to
/// each API that has an OpenAPI contract, and keeps it with what moved (<see cref="ContributionHistory"/>). What the pass could not
/// read whole leaves what was kept as it is. Whatever fails for one API, the others are counted.
/// </summary>
public sealed class KeepContributionsUseCase(IScorableContracts contracts, IApisInUse apis, IContributionStoreGateway contributions, TimeProvider clock)
{
    public async Task HandleAsync(KeepContributionsCommand command, CancellationToken cancellationToken) =>
        await EachApi.DoAsync(
            await contracts.ApisAsync(cancellationToken),
            api => KeepAsync(api.Name, cancellationToken),
            (api, reason) => new ContributionNotCountedException(api.Name, reason));

    private async Task KeepAsync(ApiName api, CancellationToken cancellationToken)
    {
        if (await apis.OfAsync(api, cancellationToken) is not { } used)
        {
            return;
        }

        var counted = ContributionGrid.Count(used);
        var kept = await contributions.OfAsync(api, cancellationToken);
        var next = kept?.Then(counted, clock.GetUtcNow()) ?? ContributionHistory.StartedBy(counted);
        if (!ReferenceEquals(next, kept))
        {
            await contributions.WriteAsync(api, next, cancellationToken);
        }
    }
}
