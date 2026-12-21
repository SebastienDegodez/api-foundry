using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadPartnerApiQuery"/> (FR-601, FR-607, NFR-07, Q5): for a person of a partner company alone, else
/// <see cref="NotAPartnerException"/>, the API of that name in the document of their company the last pass wrote: its name,
/// its version, the date it was verified and the operations of the open part of its contract. An API that exists nowhere,
/// one not open to the company and a name that is no API name all answer <see cref="PartnerPageNotFoundException"/>, the
/// same refusal with nothing in it.
/// </summary>
public sealed class ReadPartnerApiUseCase(IKeptPartnerCataloguesGateway catalogues, IUserAuthorization authorization)
{
    public async Task<PartnerApiPageViewModel> HandleAsync(ReadPartnerApiQuery query, CancellationToken cancellationToken)
    {
        var company = authorization.PartnerCompany() ?? throw new NotAPartnerException();
        var view = await catalogues.ReadAsync(company, cancellationToken);
        var found = string.IsNullOrWhiteSpace(query.Api) ? null : view?.Catalogue.Find(new ApiName(query.Api));
        if (found is null)
        {
            throw new PartnerPageNotFoundException();
        }

        var contract = view!.Content(found.Name)?.Contract;
        return new PartnerApiPageViewModel(found.Api.Name.Value, found.Api.Version.Value, found.VerifiedAt,
            [.. (contract?.Operations ?? []).Select(operation => new OperationSummaryViewModel(operation.Name, operation.Key, operation.Group))])
        {
            Description = contract?.Description,
        };
    }
}
