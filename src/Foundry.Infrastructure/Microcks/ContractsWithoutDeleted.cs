using Foundry.Application.Design;
using Foundry.Application.Shared;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// What Microcks holds, as Foundry shows it to a person (A2.9): without the APIs deleted from the catalogue now, whose contract answers as
/// one Microcks does not hold and whose traffic is bound to nothing. The passes that keep the catalogue up to date for a restoration, and
/// the rule that keeps the API of a team from being changed by another, read <see cref="WholeOf"/>. Nothing is written in Microcks.
/// </summary>
internal sealed class ContractsWithoutDeleted(IMicrocksContractsGateway whole, IDeletedApis deletions) : IMicrocksContractsGateway, IMicrocksServicesGateway
{
    /// <summary>Every API Microcks holds, those deleted from the catalogue included.</summary>
    internal static IMicrocksContractsGateway WholeOf(IMicrocksContractsGateway contracts) => contracts is ContractsWithoutDeleted shown ? shown.Whole : contracts;

    private IMicrocksContractsGateway Whole => whole;

    public async ValueTask<IReadOnlyList<ImportedApi>> ImportedApisAsync(CancellationToken cancellationToken) =>
        await ShownAsync(await whole.ImportedApisAsync(cancellationToken).ConfigureAwait(false), cancellationToken).ConfigureAwait(false);

    public async ValueTask<IReadOnlyList<ImportedApi>> ServedApisAsync(CancellationToken cancellationToken) =>
        await ShownAsync(await whole.ServedApisAsync(cancellationToken).ConfigureAwait(false), cancellationToken).ConfigureAwait(false);

    public async ValueTask<ContractDocument?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        await IsDeletedAsync(api, cancellationToken).ConfigureAwait(false) ? null : await whole.ContractOfAsync(api, cancellationToken).ConfigureAwait(false);

    public async ValueTask<MicrocksService?> ServiceOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        whole is not IMicrocksServicesGateway services || await IsDeletedAsync(api, cancellationToken).ConfigureAwait(false)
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
