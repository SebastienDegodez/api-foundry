using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadPartnerClientContractQuery"/> (FR-601, FR-607, FR-401, EP-006-S10): the contract of an API open to the
/// company of the person, read from the document the pass wrote for that company and never from the contract of the owner team,
/// so that nothing masked and no name of a team, of a repository or of another company can be in it. Its only server is the
/// mock of the company, at the address the partners reach (<c>mocks</c>).
/// Refused with <see cref="NotAPartnerException"/> for anyone else; with <see cref="ApiNotInCatalogueException"/> for an API not
/// open to the company, or closed or made private since the pass, as for one that does not exist; with
/// <see cref="PartnerContractNotReadyException"/> while the contract is older than the last decision of the owner team, so that
/// what it has just masked is never served; with <see cref="PartnerContractUnavailableException"/> when no pass will write one
/// without someone acting, no sandbox repository being declared or no operation being open; with <see cref="ContractVersionNotServedException"/> for any other version than the
/// one the company reads, whether it ever existed or not; with <see cref="MockAddressUnknownException"/> without an address.
/// </summary>
public sealed class ReadPartnerClientContractUseCase(IPartnerClientContractSources sources, IMockServedContracts served, Uri? mocks, IUserAuthorization authorization)
{
    public async Task<ClientContractViewModel> HandleAsync(ReadPartnerClientContractQuery query, CancellationToken cancellationToken)
    {
        var company = authorization.PartnerCompany() ?? throw new NotAPartnerException();
        var opening = new PartnerOpening(query.Api, company);
        var decisions = await sources.ReadAsync(cancellationToken);
        if ((await sources.ReadAsync(company, cancellationToken))?.Catalogue.Find(query.Api) is null || !decisions.IsOpen(opening)
            || (await sources.PrivateApisAsync(cancellationToken)).Hold(query.Api))
        {
            throw new ApiNotInCatalogueException(query.Api);
        }

        var decidedAt = PartnerMockDecisions.LastAbout(opening, decisions, await sources.ReadMasksAsync(cancellationToken));
        var mock = (await sources.MocksOfAsync(company, cancellationToken))?.Of(query.Api);
        if (mock is null || mock.Dates.DecidedAt != decidedAt)
        {
            throw await sources.HasSandboxAsync(cancellationToken) ? new PartnerContractNotReadyException(query.Api) : new PartnerContractUnavailableException(query.Api);
        }

        if (mock.Files.Counts.Operations == 0)
        {
            throw new PartnerContractUnavailableException(query.Api);
        }

        var version = mock.Files.Version;
        if (query.Version is { } asked && asked != version)
        {
            throw new ContractVersionNotServedException(query.Api, asked);
        }

        var microcks = mocks ?? throw new MockAddressUnknownException();
        return new ClientContractViewModel(new ApiIdentity(query.Api, version),
            served.PointedAt(mock.Files.Contract, MockAddress.Of(microcks, ApiIdentity.Of(mock.Name.Value, version.Value))));
    }
}
