using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadPartnerChangesQuery"/> (FR-609, FR-607, NFR-07): for a person of a partner company alone, else
/// <see cref="NotAPartnerException"/>, the breaking changes of that API in the document of their company the last pass wrote.
/// An API that exists nowhere and one not open to the company both answer <see cref="PartnerPageNotFoundException"/>, as its
/// page does; an open API with nothing to read answers no version, whatever the reason.
/// </summary>
public sealed class ReadPartnerChangesUseCase(IKeptPartnerCataloguesGateway catalogues, IUserAuthorization authorization)
{
    public async Task<PartnerChangesViewModel> HandleAsync(ReadPartnerChangesQuery query, CancellationToken cancellationToken)
    {
        var company = authorization.PartnerCompany() ?? throw new NotAPartnerException();
        var view = await catalogues.ReadAsync(company, cancellationToken);
        var found = view?.Catalogue.Find(new ApiName(query.Api)) ?? throw new PartnerPageNotFoundException();
        return new(found.Name.Value, [.. (view!.Content(found.Name)?.Changes ?? []).Select(PartnerVersionChangesViewModel.Of)]);
    }
}
