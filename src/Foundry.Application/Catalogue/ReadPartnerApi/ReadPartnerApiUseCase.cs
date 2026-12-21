using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadPartnerApiQuery"/> (FR-601, NFR-07, Q5): for a person of a partner company alone, else
/// <see cref="NotAPartnerException"/>, the API of that name in the view of their company the last pass wrote: its name, its
/// version and the date it was verified. An API that exists nowhere, one not open to the company and a name that is no API
/// name all answer <see cref="PartnerPageNotFoundException"/>, the same refusal with nothing in it.
/// </summary>
public sealed class ReadPartnerApiUseCase(IKeptPartnerCataloguesGateway catalogues, IUserAuthorization authorization)
{
    public async Task<PartnerApiViewModel> HandleAsync(ReadPartnerApiQuery query, CancellationToken cancellationToken)
    {
        var company = authorization.PartnerCompany() ?? throw new NotAPartnerException();
        var view = await catalogues.ReadAsync(company, cancellationToken);
        var found = string.IsNullOrWhiteSpace(query.Api) ? null : view?.Find(new ApiName(query.Api));
        return found is null ? throw new PartnerPageNotFoundException() : PartnerApiViewModel.Of(found);
    }
}
