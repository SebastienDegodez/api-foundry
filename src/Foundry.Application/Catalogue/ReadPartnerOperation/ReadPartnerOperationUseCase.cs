using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadPartnerOperationQuery"/> (FR-607, FR-104, NFR-02, NFR-07, Q2): for a person of a partner company
/// alone, else <see cref="NotAPartnerException"/>, the page of the operation of that name of an API open to their company,
/// read in the document of their company the last pass wrote (<see cref="PartnerView"/>), never in the internal view: the
/// API, the operation, the fields of its request and its verified examples. An API that exists nowhere, one not open to the
/// company and an operation its contract does not describe all answer <see cref="PartnerPageNotFoundException"/>, the same
/// refusal with nothing in it. The Markdown of the operation is this very page, written by
/// <see cref="WritePartnerOperationContextUseCase"/>.
/// </summary>
public sealed class ReadPartnerOperationUseCase(IKeptPartnerCataloguesGateway catalogues, IUserAuthorization authorization)
{
    public async Task<PartnerOperationViewModel> HandleAsync(ReadPartnerOperationQuery query, CancellationToken cancellationToken)
    {
        var company = authorization.PartnerCompany() ?? throw new NotAPartnerException();
        var view = await catalogues.ReadAsync(company, cancellationToken);
        var api = string.IsNullOrWhiteSpace(query.Api) ? null : view?.Catalogue.Find(new ApiName(query.Api));
        var content = api is null ? null : view!.Content(api.Name);
        var operation = content?.Operation(query.Operation);
        return operation is null ? throw new PartnerPageNotFoundException() : PartnerOperationViewModel.Of(api!, operation, content!.Examples);
    }
}
