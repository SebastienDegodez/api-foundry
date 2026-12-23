using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>The operations kept of an API as the masks of its owner team read them (FR-602).</summary>
internal static class MaskedDescriptions
{
    /// <summary>The contract in force of this API but what these masks hide; none when no pass described it. The fields of its responses are read only when something is masked.</summary>
    internal static async Task<MaskedDescription?> ReadAsync(IKeptApiOperationsGateway operations, CatalogueEntry entry, PartnerMasks masks, CancellationToken cancellationToken)
    {
        var api = entry.Api.Identity;
        var described = masks.Any() ? await DescribedAsync(operations, api, cancellationToken) : await operations.ReadAsync(api, cancellationToken);
        return described is null ? null : new MaskedDescription(described, entry.Examples, masks);
    }

    /// <summary>The operations of this API with the fields of their responses, as only a mask reads them; none when no pass described it.</summary>
    internal static async Task<CatalogueOperationDescription?> DescribedAsync(IKeptApiOperationsGateway operations, ApiIdentity api, CancellationToken cancellationToken) =>
        await operations.ReadAsync(api, cancellationToken) is { } described
            ? described with { Answers = await operations.AnswersOfAsync(api, cancellationToken) }
            : null;
}
