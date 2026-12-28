using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>The operations kept of an API as the masks of its owner team read them (FR-602).</summary>
internal static class MaskedDescriptions
{
    /// <summary>The contract in force of this API but what these masks hide; none when no pass described it.</summary>
    internal static async Task<MaskedDescription?> ReadAsync(IKeptApiOperationsGateway operations, CatalogueEntry entry, PartnerMasks masks, CancellationToken cancellationToken)
    {
        var described = await DescribedAsync(operations, entry.Api.Identity, cancellationToken);
        return described is null ? null : new MaskedDescription(described, entry.Examples, masks);
    }

    /// <summary>The same for a view that shows no response: they are read only when something is masked, for the names they hide.</summary>
    internal static async Task<MaskedDescription?> ReadRequestsAsync(IKeptApiOperationsGateway operations, CatalogueEntry entry, PartnerMasks masks, CancellationToken cancellationToken)
    {
        if (masks.Any())
        {
            return await ReadAsync(operations, entry, masks, cancellationToken);
        }

        return await operations.ReadAsync(entry.Api.Identity, cancellationToken) is { } described ? new MaskedDescription(described, entry.Examples, masks) : null;
    }

    /// <summary>The operations of this API with their responses; none when no pass described it.</summary>
    internal static async Task<CatalogueOperationDescription?> DescribedAsync(IKeptApiOperationsGateway operations, ApiIdentity api, CancellationToken cancellationToken) =>
        await operations.ReadAsync(api, cancellationToken) is { } described
            ? described with { Answers = await operations.AnswersOfAsync(api, cancellationToken) }
            : null;
}
