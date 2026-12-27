using Foundry.Application.Catalogue.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The implementation of <see cref="IKeptContracts"/>: the REST and Events APIs of the catalogue the last pass kept, and the text of their
/// contract it kept beside their operations, dated as the traffic counted of them, which the same pass writes. No entry point: the downstream adapters call it through the interface.
/// </summary>
public sealed class KeptContracts(IKeptCatalogueGateway catalogue, IKeptContractTextsGateway texts, IKeptApiOperationsGateway operations) : IKeptContracts
{
    public async Task<IReadOnlyList<ApiIdentity>> ApisAsync(CancellationToken cancellationToken) =>
        (await catalogue.ReadAsync(cancellationToken))?.Entries
            .Where(entry => entry.Api.HasScorableContract() && entry.Proposal is null)
            .Select(entry => entry.Api.Identity)
            .ToList() ?? [];

    public async Task<KeptContract?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        await texts.TextOfAsync(api, cancellationToken) is { } text && await operations.TrafficOfAsync(api, cancellationToken) is { } counted
            ? new KeptContract(text, counted.CountedAt)
            : null;
}
