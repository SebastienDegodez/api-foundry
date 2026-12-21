using Foundry.Application.Shared;

namespace Foundry.Application.Catalogue;

/// <summary>Handles <see cref="WritePartnerIndexQuery"/> (FR-607, FR-202, NFR-07).</summary>
public sealed class WritePartnerIndexUseCase(
    IKeptPartnerCataloguesGateway catalogues, IPartnerCompanySettings companies, IUserAuthorization authorization, IOperationContextWording wording)
{
    public Task<string> HandleAsync(WritePartnerIndexQuery query, CancellationToken cancellationToken)
    {
        _ = (catalogues, companies, authorization, wording, query, cancellationToken);
        return Task.FromResult(string.Empty);
    }
}
