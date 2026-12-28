using Foundry.Application.Catalogue.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The implementation of <see cref="IKeptContracts"/>: the REST and Events APIs of the catalogue the last pass kept, and the text of their
/// contract it kept, the last one even when its operations could not be described. No entry point: the downstream adapters call it through the interface.
/// </summary>
public sealed class KeptContracts(IKeptCatalogueGateway catalogue, IKeptContractTextsGateway texts) : IKeptContracts
{
    public async Task<IReadOnlyList<ApiIdentity>> ApisAsync(CancellationToken cancellationToken) =>
        (await catalogue.ReadAsync(cancellationToken))?.Entries
            .Where(entry => entry.Api.HasScorableContract() && entry.Proposal is null)
            .Select(entry => entry.Api.Identity)
            .ToList() ?? [];

    public async Task<string?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        await texts.UndescribedOfAsync(api, cancellationToken) ?? await texts.TextOfAsync(api, cancellationToken);
}
