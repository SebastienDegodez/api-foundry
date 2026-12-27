using Foundry.Application.Catalogue.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The implementation of <see cref="IKeptContracts"/>: the REST APIs of the catalogue the last pass kept, and the text of their
/// contract it kept beside their operations. No entry point: the downstream adapters call it through the interface.
/// </summary>
public sealed class KeptContracts(IKeptCatalogueGateway catalogue, IKeptContractTextsGateway texts) : IKeptContracts
{
    public async Task<IReadOnlyList<ApiIdentity>> ApisAsync(CancellationToken cancellationToken) =>
        (await catalogue.ReadAsync(cancellationToken))?.Entries
            .Where(entry => entry.Api.HasOpenApiContract() && entry.Proposal is null)
            .Select(entry => entry.Api.Identity)
            .ToList() ?? [];

    public Task<string?> TextOfAsync(ApiIdentity api, CancellationToken cancellationToken) => texts.TextOfAsync(api, cancellationToken);
}
