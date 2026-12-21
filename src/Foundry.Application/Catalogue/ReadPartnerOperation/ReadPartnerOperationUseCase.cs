using Foundry.Application.Shared;

namespace Foundry.Application.Catalogue;

/// <summary>Handles <see cref="ReadPartnerOperationQuery"/> (FR-607, FR-104, NFR-07).</summary>
public sealed class ReadPartnerOperationUseCase(IKeptPartnerCataloguesGateway catalogues, IUserAuthorization authorization)
{
    public Task<PartnerOperationViewModel> HandleAsync(ReadPartnerOperationQuery query, CancellationToken cancellationToken)
    {
        _ = (catalogues, authorization, cancellationToken);
        return Task.FromResult(new PartnerOperationViewModel(query.Api, string.Empty, default, query.Operation, string.Empty, null, [], []));
    }
}
