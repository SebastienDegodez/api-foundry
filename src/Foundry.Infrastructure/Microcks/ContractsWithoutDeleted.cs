using Foundry.Application.Design;
using Foundry.Application.Shared;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// What Microcks holds, as Foundry shows it to a person (A2.9): without the APIs deleted from the catalogue now, whose contract answers as
/// one Microcks does not hold and whose traffic is bound to nothing. The passes that keep the catalogue up to date for a restoration, and
/// the rule that keeps the API of a team from being changed by another, read <see cref="WholeOf"/>, always as the service account: a person who
/// may read less in Microcks neither empties what is kept for everyone nor escapes that rule. What is shown is read by
/// <paramref name="asked"/>, as the person who asks (PRD-access A1.5). Nothing is written in Microcks.
/// </summary>
internal sealed class ContractsWithoutDeleted(IMicrocksContractsGateway whole, IMicrocksContractsGateway asked, IDeletedApis deletions)
    : IMicrocksContractsGateway, IMicrocksServicesGateway
{
    public ContractsWithoutDeleted(IMicrocksContractsGateway whole, IDeletedApis deletions)
        : this(whole, whole, deletions)
    {
    }

    /// <summary>Every API Microcks holds, those deleted from the catalogue included.</summary>
    internal static IMicrocksContractsGateway WholeOf(IMicrocksContractsGateway contracts) => contracts is ContractsWithoutDeleted shown ? shown.Whole : contracts;

    /// <summary>
    /// The APIs Microcks serves, and among them those shown to the person who asks: the owner of a name is told from every version it has,
    /// never from those a person may read (§11 Isolation).
    /// </summary>
    internal static async Task<(IReadOnlyList<ImportedApi> All, IReadOnlyList<ImportedApi> Shown)> ServedOfAsync(IMicrocksContractsGateway contracts, CancellationToken cancellationToken)
    {
        // Theirs first: a person Microcks refuses is told so, and nothing else is read.
        var shown = await contracts.ServedApisAsync(cancellationToken).ConfigureAwait(false);
        return (contracts is ContractsWithoutDeleted { ReadsAsThePerson: true } split ? await split.Whole.ServedApisAsync(cancellationToken).ConfigureAwait(false) : shown, shown);
    }

    private IMicrocksContractsGateway Whole => whole;

    private bool ReadsAsThePerson => !ReferenceEquals(whole, asked);

    public async ValueTask<IReadOnlyList<ImportedApi>> ImportedApisAsync(CancellationToken cancellationToken) =>
        await ShownAsync(await asked.ImportedApisAsync(cancellationToken).ConfigureAwait(false), cancellationToken).ConfigureAwait(false);

    public async ValueTask<IReadOnlyList<ImportedApi>> ServedApisAsync(CancellationToken cancellationToken) =>
        await ShownAsync(await asked.ServedApisAsync(cancellationToken).ConfigureAwait(false), cancellationToken).ConfigureAwait(false);

    public async ValueTask<ContractDocument?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        await IsDeletedAsync(api, cancellationToken).ConfigureAwait(false) ? null : await asked.ContractOfAsync(api, cancellationToken).ConfigureAwait(false);

    public async ValueTask<ContractDocument?> ExampleContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        await IsDeletedAsync(api, cancellationToken).ConfigureAwait(false) ? null : await asked.ExampleContractOfAsync(api, cancellationToken).ConfigureAwait(false);

    public async ValueTask<MicrocksService?> ServiceOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        asked is not IMicrocksServicesGateway services || await IsDeletedAsync(api, cancellationToken).ConfigureAwait(false)
            ? null
            : await services.ServiceOfAsync(api, cancellationToken).ConfigureAwait(false);

    private async Task<bool> IsDeletedAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        (await deletions.DeletedAsync(cancellationToken).ConfigureAwait(false)).Contains(api.Name);

    private async Task<IReadOnlyList<ImportedApi>> ShownAsync(IReadOnlyList<ImportedApi> apis, CancellationToken cancellationToken)
    {
        var deleted = await deletions.DeletedAsync(cancellationToken).ConfigureAwait(false);
        return deleted.Count == 0 ? apis : [.. apis.Where(api => !deleted.Contains(api.Api.Name))];
    }
}
