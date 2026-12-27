using Foundry.Application.Catalogue.Published;
using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The APIs whose detail another context keeps and nobody reads: those no team owns (A4.2) and those deleted now (A2.9). For what is hidden
/// from everyone, the audits, the notices and the SDK repositories, never for a refusal, which would name the API without owner.
/// </summary>
internal sealed class UnownedOrDeletedApis(IUnownedApis unowned, IDeletedApis deletions) : IUnownedApis
{
    public async Task<IReadOnlySet<ApiName>> UnownedAsync(CancellationToken cancellationToken) =>
        (await unowned.UnownedAsync(cancellationToken)).Union(await deletions.DeletedAsync(cancellationToken)).ToHashSet();
}
